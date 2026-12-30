using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HeicViewer.Native;

internal static unsafe partial class Win32
{
    internal const uint WM_READY = 0x8001;
    [StructLayout(LayoutKind.Sequential)] internal struct Rect { public int Left, Top, Right, Bottom; public Rect(int x, int y, int w, int h) { Left=x; Top=y; Right=x+w; Bottom=y+h; } public readonly int Width => Right-Left; public readonly int Height => Bottom-Top; public readonly bool Contains(int x,int y) => x>=Left && x<Right && y>=Top && y<Bottom; }
    [StructLayout(LayoutKind.Sequential)] internal struct Point { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] internal struct Message { public nint Window; public uint Id; public nuint WParam; public nint LParam; public uint Time; public Point Point; public uint Private; }
    [StructLayout(LayoutKind.Sequential)] internal struct WindowClass { public uint Style; public delegate* unmanaged[Stdcall]<nint,uint,nuint,nint,nint> Proc; public int ExtraClass, ExtraWindow; public nint Instance, Icon, Cursor, Background; public char* MenuName; public char* ClassName; }
    [StructLayout(LayoutKind.Sequential)] internal struct Paint { public nint DC; public int Erase; public Rect Area; public int Restore, Update; public fixed byte Reserved[32]; }
    [StructLayout(LayoutKind.Sequential)] internal struct BitmapInfo { public uint Size; public int Width, Height; public ushort Planes, Bits; public uint Compression, ImageSize; public int XPels, YPels; public uint Colors, Important; }
    [StructLayout(LayoutKind.Sequential)] internal struct OpenFile { public uint Size; public nint Owner, Instance; public char* Filter; public nint CustomFilter; public uint MaxCustomFilter, FilterIndex; public char* File; public uint MaxFile; public nint FileTitle; public uint MaxFileTitle; public nint InitialDirectory; public char* Title; public uint Flags; public ushort FileOffset, ExtensionOffset; public nint DefaultExtension, CustomData, Hook, Template, Reserved; public uint Reserved2, FlagsEx; }
    [StructLayout(LayoutKind.Sequential)] internal struct BrowseInfo { public nint Owner, Root; public char* DisplayName; public char* Title; public uint Flags; public nint Callback, Param; public int Image; }
    [StructLayout(LayoutKind.Sequential)] internal struct MonitorInfo { public uint Size; public Rect Monitor, Work; public uint Flags; }

    [LibraryImport("kernel32", EntryPoint="GetModuleHandleW", StringMarshalling=StringMarshalling.Utf16)] internal static partial nint GetModuleHandle(string? name);
    [LibraryImport("user32", EntryPoint="RegisterClassW")] internal static partial ushort RegisterClass(ref WindowClass c);
    [LibraryImport("user32", EntryPoint="CreateWindowExW", StringMarshalling=StringMarshalling.Utf16)] internal static partial nint CreateWindow(uint ex, string cls, string title, uint style, int x,int y,int width,int height,nint parent,nint menu,nint instance,nint param);
    [LibraryImport("user32", EntryPoint="DefWindowProcW")] internal static partial nint DefWindowProc(nint w,uint m,nuint wp,nint lp);
    [LibraryImport("user32", EntryPoint="GetMessageW")] internal static partial int GetMessage(out Message m,nint w,uint min,uint max);
    [LibraryImport("user32")] internal static partial int TranslateMessage(ref Message m);
    [LibraryImport("user32", EntryPoint="DispatchMessageW")] internal static partial nint DispatchMessage(ref Message m);
    [LibraryImport("user32")] internal static partial void PostQuitMessage(int code);
    [LibraryImport("user32", EntryPoint="PostMessageW")] internal static partial int PostMessage(nint w,uint m,nuint wp,nint lp);
    [LibraryImport("user32", EntryPoint="SendMessageW")] internal static partial nint SendMessage(nint w,uint m,nuint wp,nint lp);
    [LibraryImport("user32")] internal static partial int DestroyIcon(nint icon);
    [LibraryImport("user32")] internal static partial int ShowWindow(nint w,int command);
    [LibraryImport("user32")] internal static partial int GetClientRect(nint w,out Rect r);
    [LibraryImport("user32")] internal static partial int GetWindowRect(nint w,out Rect r);
    [LibraryImport("user32")] internal static partial int InvalidateRect(nint w,nint r,int erase);
    [LibraryImport("user32")] internal static partial nint BeginPaint(nint w,out Paint paint);
    [LibraryImport("user32")] internal static partial int EndPaint(nint w,ref Paint paint);
    [LibraryImport("user32")] internal static partial int FillRect(nint dc,ref Rect rect,nint brush);
    [LibraryImport("user32", EntryPoint="DrawTextW", StringMarshalling=StringMarshalling.Utf16)] internal static partial int DrawText(nint dc,string text,int length,ref Rect r,uint format);
    [LibraryImport("user32", EntryPoint="SetWindowTextW", StringMarshalling=StringMarshalling.Utf16)] internal static partial int SetWindowText(nint w,string text);
    [LibraryImport("user32", EntryPoint="MessageBoxW", StringMarshalling=StringMarshalling.Utf16)] internal static partial int MessageBox(nint w,string text,string title,uint flags);
    [LibraryImport("user32", EntryPoint="LoadCursorW")] internal static partial nint LoadCursor(nint instance,nint name);
    [LibraryImport("user32")] internal static partial short GetKeyState(int key);
    [LibraryImport("user32")] internal static partial nint SetCapture(nint w);
    [LibraryImport("user32")] internal static partial int ReleaseCapture();
    [LibraryImport("user32")] internal static partial int SetProcessDPIAware();
    [LibraryImport("user32", EntryPoint="GetWindowLongPtrW")] internal static partial nint GetWindowLong(nint w,int index);
    [LibraryImport("user32", EntryPoint="SetWindowLongPtrW")] internal static partial nint SetWindowLong(nint w,int index,nint value);
    [LibraryImport("user32")] internal static partial int SetWindowPos(nint w,nint after,int x,int y,int width,int height,uint flags);
    [LibraryImport("user32")] internal static partial nint MonitorFromWindow(nint w,uint flags);
    [LibraryImport("user32", EntryPoint="GetMonitorInfoW")] internal static partial int GetMonitorInfo(nint monitor,ref MonitorInfo info);
    [LibraryImport("gdi32")] internal static partial nint CreateSolidBrush(uint color);
    [LibraryImport("gdi32")] internal static partial int DeleteObject(nint obj);
    [LibraryImport("gdi32")] internal static partial nint CreateCompatibleDC(nint dc);
    [LibraryImport("gdi32")] internal static partial nint CreateCompatibleBitmap(nint dc,int width,int height);
    [LibraryImport("gdi32")] internal static partial nint SelectObject(nint dc,nint obj);
    [LibraryImport("gdi32")] internal static partial int DeleteDC(nint dc);
    [LibraryImport("gdi32")] internal static partial int BitBlt(nint dest,int x,int y,int width,int height,nint source,int sx,int sy,uint rop);
    [LibraryImport("gdi32")] internal static partial int SetBkMode(nint dc,int mode);
    [LibraryImport("gdi32")] internal static partial uint SetTextColor(nint dc,uint color);
    [LibraryImport("gdi32", EntryPoint="CreateFontW", StringMarshalling=StringMarshalling.Utf16)] internal static partial nint CreateFont(int height,int width,int angle,int orientation,int weight,uint italic,uint underline,uint strike,uint charset,uint output,uint clip,uint quality,uint pitch,string face);
    [LibraryImport("gdi32")] internal static partial int SetStretchBltMode(nint dc,int mode);
    [LibraryImport("gdi32")] internal static partial int StretchDIBits(nint dc,int x,int y,int width,int height,int sx,int sy,int sw,int sh,byte* bits,ref BitmapInfo info,uint usage,uint rop);
    [LibraryImport("comdlg32", EntryPoint="GetOpenFileNameW")] internal static partial int GetOpenFileName(ref OpenFile file);
    [LibraryImport("shell32", EntryPoint="DragAcceptFiles")] internal static partial void DragAcceptFiles(nint w,int accept);
    [LibraryImport("shell32", EntryPoint="ExtractIconExW", StringMarshalling=StringMarshalling.Utf16)] internal static partial uint ExtractIconEx(string file,int index,out nint large,out nint small,uint count);
    [LibraryImport("shell32", EntryPoint="DragQueryFileW")] internal static partial uint DragQueryFile(nint drop,uint index,char* buffer,uint count);
    [LibraryImport("shell32")] internal static partial void DragFinish(nint drop);
    [LibraryImport("shell32", EntryPoint="SHBrowseForFolderW")] internal static partial nint BrowseForFolder(ref BrowseInfo info);
    [LibraryImport("shell32", EntryPoint="SHGetPathFromIDListW")] internal static partial int GetPathFromIdList(nint id,char* path);
    [LibraryImport("ole32")] internal static partial int OleInitialize(nint reserved);
    [LibraryImport("ole32")] internal static partial void OleUninitialize();
    [LibraryImport("ole32")] internal static partial void CoTaskMemFree(nint memory);
}
