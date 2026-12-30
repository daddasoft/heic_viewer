using System.IO;
using System.Windows.Media.Imaging;
using ImageMagick;

namespace HeicViewer;

public static class ImageLoader
{
    public static BitmapSource Load(string path)
    {
        // Read the primary frame, including for multi-image HEIC containers.
        using var image = new MagickImage(path, new MagickReadSettings { FrameIndex = 0, FrameCount = 1 });
        image.AutoOrient();
        using var stream = new MemoryStream(image.ToByteArray(MagickFormat.Bmp));
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }
}
