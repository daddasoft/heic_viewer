using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace HeicViewer;

public partial class MainWindow : Window
{
    private List<string> files = [];
    private int index = -1;
    private int loadVersion;
    private int folderVersion;
    private BitmapSource? bitmap;
    private double? zoom;
    private WindowState previousState;
    private bool fullscreen;
    private readonly SemaphoreSlim decodeGate = new(1);
    private CancellationTokenSource? decodeCancellation;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            var path = Environment.GetCommandLineArgs().Skip(1).FirstOrDefault();
            if (path is not null) await OpenPathAsync(path);
        };
    }

    private async void OpenImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Open a photo", Filter = "Images|*.heic;*.heif;*.jpg;*.jpeg;*.png;*.webp;*.avif;*.bmp;*.tif;*.tiff;*.gif|All files|*.*" };
        if (dialog.ShowDialog(this) == true) await OpenPathAsync(dialog.FileName);
    }

    private async void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose a photo folder" };
        if (dialog.ShowDialog(this) == true) await OpenPathAsync(dialog.FolderName);
    }

    internal async Task OpenPathAsync(string path)
    {
        var request = ++folderVersion;
        try
        {
            path = Path.GetFullPath(path);
            var isFolder = Directory.Exists(path);
            if (!isFolder && !File.Exists(path)) throw new IOException("The selected file no longer exists.");
            if (!isFolder && !ImageFiles.IsSupported(path)) throw new IOException("Choose a supported image such as HEIC, JPG, PNG, or WEBP.");
            var folder = isFolder ? path : Path.GetDirectoryName(path)!;
            var candidates = await Task.Run(() => ImageFiles.InFolder(folder));
            if (request != folderVersion) return;
            if (candidates.Count == 0) { MessageBox.Show(this, "This folder contains no supported images.", "HEIC Viewer"); return; }
            files = candidates;
            index = isFolder ? 0 : files.FindIndex(f => string.Equals(f, path, StringComparison.OrdinalIgnoreCase));
            if (index < 0) { files.Add(path); index = files.Count - 1; }
            await ShowCurrentAsync();
        }
        catch (Exception ex) { if (request == folderVersion) MessageBox.Show(this, ex.Message, "Could not open", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private async Task ShowCurrentAsync()
    {
        var version = ++loadVersion;
        decodeCancellation?.Cancel();
        decodeCancellation?.Dispose();
        decodeCancellation = new CancellationTokenSource();
        var cancellation = decodeCancellation.Token;
        var path = files[index];
        FileTitle.Text = Path.GetFileName(path);
        FileTitle.ToolTip = path;
        Title = $"{Path.GetFileName(path)} — HEIC Viewer";
        Counter.Text = $"{index + 1} / {files.Count} images";
        Previous.IsEnabled = index > 0;
        Next.IsEnabled = index < files.Count - 1;
        bitmap = null;
        Photo.Source = null;
        EmptyState.Visibility = Visibility.Collapsed;
        Loading.Visibility = Visibility.Visible;
        ZoomIn.IsEnabled = ZoomOut.IsEnabled = Fit.IsEnabled = false;
        Details.Text = "Opening…";
        Details.ToolTip = null;
        try
        {
            // Keep rapid navigation from decoding many large photos simultaneously.
            await decodeGate.WaitAsync(cancellation);
            BitmapSource result;
            try { result = await Task.Run(() => ImageLoader.Load(path), cancellation); }
            finally { decodeGate.Release(); }
            if (version != loadVersion) return;
            bitmap = result;
            Photo.Source = bitmap;
            zoom = null;
            UpdateImageSize();
            Viewport.ScrollToHome();
            var size = new FileInfo(path).Length;
            Details.Text = $"{bitmap.PixelWidth:N0} × {bitmap.PixelHeight:N0} · {Path.GetExtension(path).TrimStart('.').ToUpperInvariant()} · {size / 1048576d:0.##} MB";
            ZoomIn.IsEnabled = ZoomOut.IsEnabled = Fit.IsEnabled = true;
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (version != loadVersion) return;
            bitmap = null;
            Photo.Source = null;
            EmptyTitle.Text = "This photo couldn’t be opened.";
            EmptyDescription.Text = "The file may be damaged or use an unsupported image variant. You can still browse to the next photo.";
            EmptyState.Visibility = Visibility.Visible;
            Details.Text = "Unable to decode image";
            Details.ToolTip = ex.Message;
        }
        finally { if (version == loadVersion) Loading.Visibility = Visibility.Collapsed; }
    }

    internal async Task MoveAsync(int delta)
    {
        var target = index + delta;
        if (target < 0 || target >= files.Count) return;
        index = target;
        await ShowCurrentAsync();
    }

    private async void Previous_Click(object sender, RoutedEventArgs e) => await MoveAsync(-1);
    private async void Next_Click(object sender, RoutedEventArgs e) => await MoveAsync(1);
    private async void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths && paths.Length > 0) await OpenPathAsync(paths[0]);
    }

    private void UpdateImageSize()
    {
        if (bitmap is null) return;
        var fit = Math.Min(Math.Max(1, Viewport.ActualWidth - 20) / bitmap.PixelWidth, Math.Max(1, Viewport.ActualHeight - 20) / bitmap.PixelHeight);
        var scale = zoom ?? Math.Min(1, fit);
        Photo.Width = bitmap.PixelWidth * scale;
        Photo.Height = bitmap.PixelHeight * scale;
        Fit.Content = zoom is null ? "Fit" : $"{scale:P0}";
    }

    private void ChangeZoom(double factor)
    {
        if (bitmap is null) return;
        zoom = Math.Clamp((zoom ?? Photo.Width / bitmap.PixelWidth) * factor, 0.05, 8);
        UpdateImageSize();
    }

    private void ZoomOut_Click(object sender, RoutedEventArgs e) => ChangeZoom(1 / 1.25);
    private void ZoomIn_Click(object sender, RoutedEventArgs e) => ChangeZoom(1.25);
    private void Fit_Click(object sender, RoutedEventArgs e) { zoom = null; UpdateImageSize(); }
    private void Viewport_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateImageSize();
    private void Viewport_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (!Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) return;
        ChangeZoom(e.Delta > 0 ? 1.25 : 1 / 1.25);
        e.Handled = true;
    }

    private void ToggleFullscreen()
    {
        if (fullscreen) { WindowStyle = WindowStyle.SingleBorderWindow; WindowState = previousState; ResizeMode = ResizeMode.CanResize; }
        else { previousState = WindowState; WindowState = WindowState.Normal; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; WindowState = WindowState.Maximized; }
        fullscreen = !fullscreen;
    }

    private async void Window_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Left: case Key.PageUp: await MoveAsync(-1); break;
            case Key.Right: case Key.PageDown: await MoveAsync(1); break;
            case Key.O when Keyboard.Modifiers.HasFlag(ModifierKeys.Control): OpenImage_Click(this, new RoutedEventArgs()); break;
            case Key.Add: case Key.OemPlus: ChangeZoom(1.25); break;
            case Key.Subtract: case Key.OemMinus: ChangeZoom(1 / 1.25); break;
            case Key.D0: case Key.NumPad0: zoom = null; UpdateImageSize(); break;
            case Key.F11: ToggleFullscreen(); break;
            case Key.Escape when fullscreen: ToggleFullscreen(); break;
            default: return;
        }
        e.Handled = true;
    }
}
