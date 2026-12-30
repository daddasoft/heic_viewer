using System.IO;
using System.Runtime.InteropServices;

namespace HeicViewer;

public static class ImageFiles
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
        { ".heic", ".heif", ".jpg", ".jpeg", ".png", ".webp", ".avif", ".bmp", ".tif", ".tiff", ".gif" };

    public static bool IsSupported(string path) => Extensions.Contains(Path.GetExtension(path));

    public static List<string> InFolder(string folder) => Directory.EnumerateFiles(folder)
        .Where(IsSupported).OrderBy(p => Path.GetFileName(p), NaturalComparer.Instance).ToList();

    private sealed class NaturalComparer : IComparer<string>
    {
        public static readonly NaturalComparer Instance = new();
        public int Compare(string? x, string? y) => StrCmpLogicalW(x ?? "", y ?? "");
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        private static extern int StrCmpLogicalW(string x, string y);
    }
}
