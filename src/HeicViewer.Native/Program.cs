using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HeicViewer;
using ImageMagick;
using static HeicViewer.Native.Win32;

namespace HeicViewer.Native;

internal static class Program
{
    private sealed record Frame(byte[] Pixels, int Width, int Height);
    private sealed record Completion(int Version, Frame? Frame, string? Error);
    private sealed record ActionButton(Rect Bounds, string Text, Action Action, bool Enabled = true, bool Accent = false);
    private static readonly ConcurrentQueue<Completion> completions = new();
    private static readonly SemaphoreSlim decodeGate = new(1);
    private static readonly List<ActionButton> buttons = [];
    private static List<string> files = [];
    private static nint window, font, titleFont, largeIcon, smallIcon;
    private static int index = -1, version, width = 1160, height = 780;
    private static Frame? frame;
    private static bool loading, fullscreen, dragging;
    private static string error = "", detail = "Ctrl+O to open · F11 for fullscreen";
    private static double? zoom;
    private static int panX, panY, mouseX, mouseY;
    private static Rect savedBounds;
    private static nint savedStyle;
    private static uint Rgb(byte r, byte g, byte b) => (uint)(r | g << 8 | b << 16);
    private static readonly uint background = Rgb(16,18,22), foreground = Rgb(236,238,243), muted = Rgb(150,157,170), accent = Rgb(184,215,173);

    [STAThread]
    private static unsafe int Main(string[] args)
    {
        SetProcessDPIAware();
        OleInitialize(0);
        font = CreateFont(-15,0,0,0,400,0,0,0,1,0,0,5,0,"Segoe UI");
        titleFont = CreateFont(-23,0,0,0,500,0,0,0,1,0,0,5,0,"Segoe UI");
        var instance = GetModuleHandle(null);
        // Use the executable's embedded icon for the title bar and task switcher.
        if (Environment.ProcessPath is string executable)
            ExtractIconEx(executable,0,out largeIcon,out smallIcon,1);
        fixed (char* cls = "HeicViewerNativeWindow")
        {
            var definition = new WindowClass { Proc = &WindowProc, Instance = instance, Icon = largeIcon, Cursor = LoadCursor(0,32512), ClassName = cls };
            if (RegisterClass(ref definition) == 0) return 1;
        }
        window = CreateWindow(0,"HeicViewerNativeWindow","HEIC Viewer · Native AOT",0x00CF0000,unchecked((int)0x80000000),unchecked((int)0x80000000),1160,780,0,0,instance,0);
        if (window == 0) return 1;
        if (smallIcon!=0) SendMessage(window,0x0080,0,smallIcon); // WM_SETICON / ICON_SMALL
        if (largeIcon!=0) SendMessage(window,0x0080,1,largeIcon); // WM_SETICON / ICON_BIG
        DragAcceptFiles(window,1);
        if (args.FirstOrDefault() == "--self-test")
        {
            try { SelfTest(args.Skip(1).FirstOrDefault()); return 0; }
            catch (Exception ex) { File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"self-test-result.txt"),ex.ToString()); return 1; }
            finally { ReleaseResources(); }
        }
        ShowWindow(window,5);
        if (args.Length > 0) OpenPath(args[0]);
        while (GetMessage(out var message,0,0,0) > 0) { TranslateMessage(ref message); DispatchMessage(ref message); }
        ReleaseResources();
        return 0;
    }

    private static void ReleaseResources()
    {
        DeleteObject(font); DeleteObject(titleFont);
        if (largeIcon!=0) DestroyIcon(largeIcon);
        if (smallIcon!=0 && smallIcon!=largeIcon) DestroyIcon(smallIcon);
        OleUninitialize();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe nint WindowProc(nint hwnd,uint message,nuint wp,nint lp)
    {
        if (window == 0) window = hwnd;
        try
        {
            switch (message)
            {
                case 0x0024: ((Point*)lp)[3] = new Point { X=880, Y=520 }; return 0;
                case 0x0002: Interlocked.Increment(ref version); PostQuitMessage(0); return 0;
                case 0x0014: return 1;
                case 0x0005: GetClientRect(hwnd,out var rect); width=rect.Width; height=rect.Height; Refresh(); return 0;
                case 0x000F: PaintWindow(hwnd); return 0;
                case WM_READY: DrainCompletions(); return 0;
                case 0x0100: Key((int)wp); return 0;
                case 0x0202:
                    if (dragging) { dragging=false; ReleaseCapture(); return 0; }
                    var x = (short)((long)lp & 0xffff); var y = (short)(((long)lp >> 16) & 0xffff);
                    foreach (var button in buttons.ToArray()) if (button.Enabled && button.Bounds.Contains(x,y)) { button.Action(); break; }
                    return 0;
                case 0x0201:
                    mouseX=(short)((long)lp & 0xffff); mouseY=(short)(((long)lp >> 16)&0xffff);
                    if (zoom is not null && frame is not null && mouseY>86 && mouseY<height-78) { dragging=true; SetCapture(hwnd); }
                    return 0;
                case 0x0200:
                    if (dragging) { var mx=(short)((long)lp&0xffff); var my=(short)(((long)lp>>16)&0xffff); panX+=mx-mouseX; panY+=my-mouseY; mouseX=mx; mouseY=my; Refresh(); }
                    return 0;
                case 0x0215: dragging=false; return 0;
                case 0x020A:
                    if (GetKeyState(0x11)<0) ChangeZoom((short)((ulong)wp>>16)>0 ? 1.25 : 0.8);
                    else Move((short)((ulong)wp>>16)>0 ? -1 : 1);
                    return 0;
                case 0x0233: Drop((nint)wp); return 0;
            }
        }
        catch (Exception ex) { error=ex.Message; loading=false; Refresh(); }
        return DefWindowProc(hwnd,message,wp,lp);
    }

    private static void Refresh() { if (window!=0) InvalidateRect(window,0,0); }
    private static Frame Decode(string path)
    {
        using var image = new MagickImage(path,new MagickReadSettings { FrameIndex=0,FrameCount=1 });
        image.AutoOrient();
        image.BackgroundColor = new MagickColor("#101216");
        image.Alpha(AlphaAction.Remove);
        image.Depth = 8;
        return new Frame(image.ToByteArray(MagickFormat.Bgra),checked((int)image.Width),checked((int)image.Height));
    }

    private static void OpenPath(string path)
    {
        try
        {
            path=Path.GetFullPath(path);
            var folder=Directory.Exists(path);
            if (!folder && (!File.Exists(path) || !ImageFiles.IsSupported(path))) throw new IOException("Choose a supported image or a folder containing photos.");
            var nextFiles=ImageFiles.InFolder(folder ? path : Path.GetDirectoryName(path)!);
            if (nextFiles.Count==0) throw new IOException("This folder contains no supported images.");
            files=nextFiles;
            index=folder ? 0 : files.FindIndex(p=>string.Equals(p,path,StringComparison.OrdinalIgnoreCase));
            if (index<0) { files.Add(path); index=files.Count-1; }
            LoadCurrent();
        }
        catch (Exception ex) { MessageBox(window,ex.Message,"Could not open",0x30); }
    }

    private static void LoadCurrent()
    {
        var request=Interlocked.Increment(ref version);
        var path=files[index];
        frame=null; loading=true; error=""; zoom=null; panX=panY=0;
        SetWindowText(window,$"{Path.GetFileName(path)} — HEIC Viewer · Native AOT");
        Refresh();
        _ = Task.Run(async () =>
        {
            await decodeGate.WaitAsync();
            try
            {
                if (request!=Volatile.Read(ref version)) return;
                Frame? decoded=null; string? failure=null;
                try { decoded=Decode(path); } catch (Exception ex) { failure=ex.Message; }
                completions.Enqueue(new Completion(request,decoded,failure));
                PostMessage(window,WM_READY,0,0);
            }
            finally { decodeGate.Release(); }
        });
    }

    private static void DrainCompletions()
    {
        while (completions.TryDequeue(out var completion))
        {
            if (completion.Version!=version) continue;
            loading=false; frame=completion.Frame; error=completion.Error ?? "";
            detail=frame is null ? "Unable to decode image · continue with ← or →" : $"{frame.Width:N0} × {frame.Height:N0} · {Path.GetExtension(files[index]).TrimStart('.').ToUpperInvariant()}";
            Refresh();
        }
    }

    private static void Move(int delta) { if (index+delta>=0 && index+delta<files.Count) { index+=delta; LoadCurrent(); } }
    private static double FitScale() => frame is null ? 1 : Math.Min(1,Math.Min(Math.Max(1,width-48d)/frame.Width,Math.Max(1,height-210d)/frame.Height));
    private static void ChangeZoom(double factor) { if (frame is null) return; zoom=Math.Clamp((zoom ?? FitScale())*factor,0.05,8); Refresh(); }
    private static void FitImage() { zoom=null; panX=panY=0; Refresh(); }
    private static void Key(int key)
    {
        switch (key)
        {
            case 0x25: case 0x21: Move(-1); break;
            case 0x27: case 0x22: Move(1); break;
            case 0x4F when GetKeyState(0x11)<0: OpenImage(); break;
            case 0xBB: case 0x6B: ChangeZoom(1.25); break;
            case 0xBD: case 0x6D: ChangeZoom(0.8); break;
            case 0x30: case 0x60: FitImage(); break;
            case 0x7A: ToggleFullscreen(); break;
            case 0x1B when fullscreen: ToggleFullscreen(); break;
        }
    }

    private static unsafe void OpenImage()
    {
        var buffer=new char[32768];
        fixed (char* path=buffer)
        fixed (char* filter="Images\0*.heic;*.heif;*.jpg;*.jpeg;*.png;*.webp;*.avif;*.bmp;*.tif;*.tiff;*.gif\0All files\0*.*\0\0")
        fixed (char* title="Open a photo")
        {
            var dialog=new OpenFile { Size=(uint)sizeof(OpenFile),Owner=window,Filter=filter,File=path,MaxFile=(uint)buffer.Length,Title=title,Flags=0x00081800 };
            if (GetOpenFileName(ref dialog)!=0) OpenPath(new string(path));
        }
    }

    private static unsafe void OpenFolder()
    {
        char* display=stackalloc char[260]; char* path=stackalloc char[260];
        fixed (char* title="Choose a photo folder")
        {
            var info=new BrowseInfo { Owner=window,DisplayName=display,Title=title,Flags=0x41 };
            var id=BrowseForFolder(ref info);
            if (id==0) return;
            try { if (GetPathFromIdList(id,path)!=0) OpenPath(new string(path)); }
            finally { CoTaskMemFree(id); }
        }
    }

    private static unsafe void Drop(nint drop)
    {
        try { var length=DragQueryFile(drop,0,null,0); var text=new char[length+1]; fixed(char* p=text) { DragQueryFile(drop,0,p,(uint)text.Length); OpenPath(new string(p)); } }
        finally { DragFinish(drop); }
    }

    private static void ToggleFullscreen()
    {
        if (!fullscreen)
        {
            GetWindowRect(window,out savedBounds); savedStyle=GetWindowLong(window,-16);
            var monitor=new MonitorInfo { Size=(uint)Marshal.SizeOf<MonitorInfo>() };
            if (GetMonitorInfo(MonitorFromWindow(window,2),ref monitor)==0) return;
            SetWindowLong(window,-16,savedStyle & ~(nint)0x00CF0000);
            SetWindowPos(window,0,monitor.Monitor.Left,monitor.Monitor.Top,monitor.Monitor.Width,monitor.Monitor.Height,0x24);
        }
        else { SetWindowLong(window,-16,savedStyle); SetWindowPos(window,0,savedBounds.Left,savedBounds.Top,savedBounds.Width,savedBounds.Height,0x24); }
        fullscreen=!fullscreen;
    }

    private static void Fill(nint dc,Rect r,uint color) { var brush=CreateSolidBrush(color); FillRect(dc,ref r,brush); DeleteObject(brush); }
    private static void Text(nint dc,string text,Rect r,uint color,bool large=false,bool center=false)
    {
        SelectObject(dc,large ? titleFont : font); SetTextColor(dc,color); SetBkMode(dc,1);
        DrawText(dc,text,-1,ref r,(center ? 1u : 0u)|0x20|0x4|0x8000|0x800);
    }
    private static void Button(nint dc,Rect r,string text,Action action,bool enabled=true,bool green=false)
    {
        buttons.Add(new ActionButton(r,text,action,enabled,green));
        Fill(dc,r,green ? accent : Rgb(36,40,49));
        Text(dc,text,r,green ? background : enabled ? foreground : Rgb(86,91,100),center:true);
    }
    private static unsafe void PaintWindow(nint hwnd)
    {
        var target=BeginPaint(hwnd,out var paint);
        var dc=CreateCompatibleDC(target);
        var surface=CreateCompatibleBitmap(target,Math.Max(1,width),Math.Max(1,height));
        var previous=SelectObject(dc,surface);
        try { Draw(dc); BitBlt(target,0,0,width,height,dc,0,0,0x00CC0020); }
        finally { SelectObject(dc,previous); DeleteObject(surface); DeleteDC(dc); EndPaint(hwnd,ref paint); }
    }
    private static unsafe void Draw(nint dc)
    {
        buttons.Clear(); Fill(dc,new Rect(0,0,width,height),background);
        if (frame is not null)
        {
            var scale=zoom ?? FitScale(); var w=(int)(frame.Width*scale); var h=(int)(frame.Height*scale);
            var x=(width-w)/2+panX; var y=86+(Math.Max(1,height-164)-h)/2+panY;
            var info=new BitmapInfo { Size=40,Width=frame.Width,Height=-frame.Height,Planes=1,Bits=32 };
            SetStretchBltMode(dc,4);
            fixed(byte* pixels=frame.Pixels) StretchDIBits(dc,x,y,w,h,0,0,frame.Width,frame.Height,pixels,ref info,0,0x00CC0020);
        }
        else
        {
            Text(dc,loading ? "Opening image…" : error.Length>0 ? "This photo couldn’t be opened." : "Your photos, beautifully simple.",new Rect(30,height/2-65,width-60,45),foreground,true,true);
            Text(dc,loading ? "" : error.Length>0 ? "The file may be damaged. Continue browsing with ← and →." : "Drop a photo or folder here. Use ← and → to browse the folder.",new Rect(30,height/2-8,width-60,35),muted,center:true);
            if (!loading) Button(dc,new Rect(width/2-84,height/2+48,168,42),"Choose an image",OpenImage,true,true);
        }
        Fill(dc,new Rect(0,0,width,86),background); Fill(dc,new Rect(0,height-78,width,78),background);
        Fill(dc,new Rect(0,85,width,1),Rgb(42,45,53)); Fill(dc,new Rect(0,height-78,width,1),Rgb(42,45,53));
        Text(dc,"HEIC VIEWER · NATIVE AOT",new Rect(24,12,width-360,24),accent);
        Text(dc,index<0 ? "A little space for your photos." : Path.GetFileName(files[index]),new Rect(24,39,width-360,32),foreground,true);
        Button(dc,new Rect(width-292,23,126,40),"Open folder",OpenFolder);
        Button(dc,new Rect(width-152,23,128,40),"Open image",OpenImage,true,true);
        Text(dc,index<0 ? "No image selected" : $"{index+1} / {files.Count} images",new Rect(24,height-65,Math.Max(10,width/2-166),24),foreground);
        Text(dc,detail,new Rect(24,height-40,Math.Max(10,width/2-166),24),muted);
        Button(dc,new Rect(width/2-132,height-59,124,40),"← Previous",()=>Move(-1),index>0);
        Button(dc,new Rect(width/2+4,height-59,124,40),"Next →",()=>Move(1),index>=0 && index<files.Count-1);
        Button(dc,new Rect(width-200,height-59,40,40),"−",()=>ChangeZoom(0.8),frame is not null);
        Button(dc,new Rect(width-150,height-59,76,40),zoom is null ? "Fit" : $"{zoom:P0}",FitImage,frame is not null);
        Button(dc,new Rect(width-64,height-59,40,40),"+",()=>ChangeZoom(1.25),frame is not null);
    }

    private static void SelfTest(string? sample)
    {
        var results=new List<string>();
        void Check(bool condition,string label) { if (!condition) throw new Exception("FAIL: "+label); results.Add("PASS: "+label); }
        void Wait()
        {
            var deadline=DateTime.UtcNow.AddSeconds(40);
            while (loading && DateTime.UtcNow<deadline) { Thread.Sleep(10); DrainCompletions(); }
            Check(!loading,"Decode completed");
        }
        var directory=Path.Combine(Path.GetTempPath(),"HeicViewerNative-"+Guid.NewGuid());
        Directory.CreateDirectory(directory);
        try
        {
            Check(!RuntimeFeature.IsDynamicCodeSupported,"Dynamic code generation disabled in native build");
            Check(largeIcon!=0 && smallIcon!=0 && SendMessage(window,0x007F,0,0)==smallIcon && SendMessage(window,0x007F,1,0)==largeIcon,"Embedded app icon applied to native window");
            Check(MagickNET.SupportedFormats.Any(f => f.Format == MagickFormat.Heic && f.SupportsReading),"Native HEIC reader available");
            using(var image=new MagickImage(MagickColors.Coral,320,200)) { image.Write(Path.Combine(directory,"photo2.PNG")); image.Write(Path.Combine(directory,"photo10.jpg")); }
            File.WriteAllText(Path.Combine(directory,"photo3.heic"),"damaged");
            File.WriteAllText(Path.Combine(directory,"notes.txt"),"skip");
            OpenPath(directory); Wait();
            Check(files.Select(Path.GetFileName).SequenceEqual(new[]{"photo2.PNG","photo3.heic","photo10.jpg"}),"Natural folder sorting and filtering");
            Check(index==0 && frame is {Width:320,Height:200} && frame.Pixels.Length==320*200*4,$"Native pixel decoding ({frame?.Width} × {frame?.Height}, {frame?.Pixels.Length} bytes; {error})");
            Move(-1); Check(index==0,"First image boundary");
            Key(0x27); Wait(); Check(frame is null && error.Length>0,"Corrupt image handled");
            Key(0x27); Wait(); Check(index==2 && frame is not null,"Next recovers after corrupt file");
            Move(1); Check(index==2,"Last image boundary");
            Key(0x25); Key(0x25); Wait(); Check(index==0 && frame is not null,"Rapid previous navigation");
            ChangeZoom(1.25); Check(zoom is not null,"Zoom"); FitImage(); Check(zoom is null,"Fit");
            if (!string.IsNullOrEmpty(sample)) { OpenPath(sample); Wait(); Check(frame is not null && frame.Width>0 && frame.Height>0,"Real HEIC decoding in Native AOT"); }
            // Exercise the actual GDI paint path on the hidden native window.
            PaintWindow(window); Check(buttons.Count==7,"Native GDI window rendering");
            results.Add("All Native AOT self-tests passed.");
            File.WriteAllLines(Path.Combine(AppContext.BaseDirectory,"self-test-result.txt"),results);
        }
        finally { Directory.Delete(directory,true); }
    }
}
