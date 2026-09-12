using System.IO;

namespace Peter28.Tools;

public static class ScanPathTools
{
    public static string Normalize(string path) => Path.GetFullPath(path.Trim().Trim('"')).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

    public static bool IsWithin(string path, IEnumerable<string> roots)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path)) return false;
        try { return roots.Any(root => Normalize(path).StartsWith(Normalize(root), StringComparison.OrdinalIgnoreCase)); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException) { return false; }
    }

    public static bool IsSteamGame(string key, string location, string uninstall)
        => key.StartsWith("Steam App ", StringComparison.OrdinalIgnoreCase)
        || location.Replace('/', '\\').Split('\\').Any(p => p.Equals("steamapps", StringComparison.OrdinalIgnoreCase))
        || uninstall.Contains("steam://uninstall/", StringComparison.OrdinalIgnoreCase)
        || (uninstall.Contains("steam", StringComparison.OrdinalIgnoreCase) && uninstall.Contains("-uninstall", StringComparison.OrdinalIgnoreCase));

    public static bool IsLinked(string path)
    {
        for (DirectoryInfo? directory = new(path); directory != null; directory = directory.Parent)
            if ((directory.Attributes & FileAttributes.ReparsePoint) != 0) return true;
        return false;
    }
}
