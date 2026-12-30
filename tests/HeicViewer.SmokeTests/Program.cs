using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HeicViewer;
using ImageMagick;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        var app = new Application();
        var result = 1;
        app.Startup += async (_, _) =>
        {
            var folder = Path.Combine(Path.GetTempPath(), "HeicViewerTests-" + Guid.NewGuid());
            Directory.CreateDirectory(folder);
            MainWindow? window = null;
            try
            {
                using (var image = new MagickImage(MagickColors.Coral, 320, 200))
                {
                    image.Write(Path.Combine(folder, "photo2.PNG"));
                    image.Write(Path.Combine(folder, "photo10.jpg"));
                }
                File.WriteAllText(Path.Combine(folder, "notes.txt"), "skip me");
                File.WriteAllText(Path.Combine(folder, "photo3.heic"), "corrupt image");
                Directory.CreateDirectory(Path.Combine(folder, "nested"));
                File.WriteAllText(Path.Combine(folder, "nested", "hidden.png"), "skip subfolder");
                var files = ImageFiles.InFolder(folder);
                Check(files.Select(Path.GetFileName).SequenceEqual(new[] { "photo2.PNG", "photo3.heic", "photo10.jpg" }), "Natural sorting, case-insensitive extensions, non-images and subfolders");
                var bitmap = ImageLoader.Load(files[0]);
                Check(bitmap.PixelWidth == 320 && bitmap.PixelHeight == 200 && bitmap.IsFrozen, "Decode and release input file");
                using (File.Open(files[0], FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                Check(MagickNET.SupportedFormats.Any(f => f.Format == MagickFormat.Heic && f.SupportsReading), "Native HEIC reader available");
                var samplePath = Environment.GetEnvironmentVariable("HEIC_TEST_IMAGE");
                if (!string.IsNullOrEmpty(samplePath))
                {
                    var heic = ImageLoader.Load(samplePath);
                    Check(heic.PixelWidth > 0 && heic.PixelHeight > 0, $"Real HEIC decoding ({heic.PixelWidth} x {heic.PixelHeight})");
                }
                window = new MainWindow();
                window.Show();
                await window.OpenPathAsync(files[0]);
                Check(((Image)window.FindName("Photo")).Source is not null, "Window renders selected image");
                Check(!((Button)window.FindName("Previous")).IsEnabled, "Previous disabled at first file");
                await window.MoveAsync(1);
                Check(((TextBlock)window.FindName("Details")).Text == "Unable to decode image", "Corrupt file shows recoverable error");
                await window.MoveAsync(1);
                Check(((Image)window.FindName("Photo")).Source is not null, "Navigation recovers after corrupt image");
                Check(!((Button)window.FindName("Next")).IsEnabled, "Next disabled at last file");
                await window.MoveAsync(-1);
                await window.MoveAsync(-1);
                Check(((TextBlock)window.FindName("Counter")).Text == "1 / 3 images", "Previous navigation");
                await Task.WhenAll(window.MoveAsync(1), window.MoveAsync(1));
                Check(((TextBlock)window.FindName("Counter")).Text == "3 / 3 images" && ((Image)window.FindName("Photo")).Source is not null, "Rapid navigation keeps latest image");
                await window.OpenPathAsync(folder);
                Check(((TextBlock)window.FindName("Counter")).Text == "1 / 3 images", "Open folder starts with first image");
                if (!string.IsNullOrEmpty(samplePath))
                {
                    await window.OpenPathAsync(samplePath);
                    Check(((Image)window.FindName("Photo")).Source is not null, "Window displays real HEIC image");
                }
                var screenshot = Environment.GetEnvironmentVariable("HEIC_TEST_SCREENSHOT");
                if (!string.IsNullOrEmpty(screenshot))
                {
                    window.UpdateLayout();
                    var rendered = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                    rendered.Render(window);
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(rendered));
                    using var output = File.Create(screenshot);
                    encoder.Save(output);
                }
                Console.WriteLine("All smoke tests passed.");
                result = 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); }
            finally
            {
                window?.Close();
                Directory.Delete(folder, true);
                app.Shutdown(result);
            }
        };
        app.Run();
        return result;
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new Exception("FAIL: " + description);
        Console.WriteLine("PASS: " + description);
    }
}
