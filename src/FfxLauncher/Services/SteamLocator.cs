using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace FfxLauncher.Services;

public static class SteamLocator
{
    private const string GameFolderName = "FINAL FANTASY FFX&FFX-2 HD Remaster";

    public static string? FindGameDirectory(string? preferredPath = null)
    {
        if (!string.IsNullOrWhiteSpace(preferredPath) && IsValidGameDirectory(preferredPath))
            return preferredPath;

        var candidates = new List<string>();

        // 1. Query Steam install path from Windows Registry
        var steamPath = GetSteamInstallPath();
        if (!string.IsNullOrWhiteSpace(steamPath))
        {
            candidates.Add(Path.Combine(steamPath, "steamapps", "common", GameFolderName));

            // Parse libraryfolders.vdf for additional Steam drives (e.g. D:\Steam, E:\SteamLibrary)
            var vdfPath = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
            if (File.Exists(vdfPath))
            {
                try
                {
                    var text = File.ReadAllText(vdfPath);
                    var matches = Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\"");
                    foreach (Match m in matches)
                    {
                        var lib = m.Groups[1].Value.Replace(@"\\", @"\");
                        candidates.Add(Path.Combine(lib, "steamapps", "common", GameFolderName));
                    }
                }
                catch
                {
                    // Ignore VDF parse errors
                }
            }
        }

        // 2. Fallback common Steam library locations across fixed drives
        foreach (var drive in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady))
        {
            var root = drive.RootDirectory.FullName;
            candidates.Add(Path.Combine(root, "Steam", "steamapps", "common", GameFolderName));
            candidates.Add(Path.Combine(root, "SteamLibrary", "steamapps", "common", GameFolderName));
            candidates.Add(Path.Combine(root, "Program Files (x86)", "Steam", "steamapps", "common", GameFolderName));
            candidates.Add(Path.Combine(root, "Games", "Steam", "steamapps", "common", GameFolderName));
        }

        foreach (var path in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (IsValidGameDirectory(path))
                return path;
        }

        return null;
    }

    public static bool IsValidGameDirectory(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) return false;
        return File.Exists(Path.Combine(path, "FFX.exe")) || File.Exists(Path.Combine(path, "FFX-2.exe"));
    }

    private static string? GetSteamInstallPath()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            var path = key?.GetValue("SteamPath") as string ?? key?.GetValue("SteamExe") as string;
            if (!string.IsNullOrWhiteSpace(path))
            {
                path = path.Replace('/', '\\');
                if (File.Exists(path)) path = Path.GetDirectoryName(path);
                if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
                    return path;
            }
        }
        catch { }

        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam");
            var path = key?.GetValue("InstallPath") as string;
            if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
                return path;
        }
        catch { }

        return null;
    }
}
