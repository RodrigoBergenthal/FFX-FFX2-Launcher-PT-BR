using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace FfxLauncher.Services;

/// <summary>
/// Busca inteligente da instalação Steam de FINAL FANTASY X/X-2 HD Remaster (AppID 359870):
/// 1. Registro Windows "Steam App 359870" (InstallLocation — 64-bit e WOW6432Node)
/// 2. libraryfolders.vdf + appmanifest_359870.acf (installdir) de cada biblioteca Steam
/// 3. Varredura em discos fixos C..Z (Steam, SteamLibrary, Program Files, Games, Jogos)
/// Prioridade: pasta com exe + data\FFX_Data.vbf / FFX2_Data.vbf > pasta apenas com exe.
/// </summary>
public static class SteamLocator
{
    private const string SteamAppId = "359870";
    private const string GameFolderName = "FINAL FANTASY FFX&FFX-2 HD Remaster";

    public static string? FindGameDirectory(string? cachedPath = null)
    {
        var candidates = new List<string>();

        // 0. Cached path (if still valid)
        if (!string.IsNullOrWhiteSpace(cachedPath))
            candidates.Add(cachedPath);

        // 1. Windows Uninstall Registry for Steam App 359870 (exact InstallLocation)
        TryAddRegistryInstallLocation(Registry.LocalMachine, $@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App {SteamAppId}", candidates);
        TryAddRegistryInstallLocation(Registry.LocalMachine, $@"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Steam App {SteamAppId}", candidates);
        TryAddRegistryInstallLocation(Registry.CurrentUser, $@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App {SteamAppId}", candidates);

        // 2. Steam root + libraryfolders.vdf + appmanifest_359870.acf
        var steamLibraries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var steamPath = GetSteamInstallPath();
        if (!string.IsNullOrWhiteSpace(steamPath))
        {
            steamLibraries.Add(steamPath);
            var vdfPath = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
            if (File.Exists(vdfPath))
            {
                try
                {
                    var text = File.ReadAllText(vdfPath);
                    foreach (Match m in Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\""))
                    {
                        var lib = m.Groups[1].Value.Replace(@"\\", @"\").Trim();
                        if (!string.IsNullOrWhiteSpace(lib))
                            steamLibraries.Add(lib);
                    }
                }
                catch { }
            }
        }

        foreach (var lib in steamLibraries)
        {
            // Check appmanifest_359870.acf for exact installdir first
            var acfPath = Path.Combine(lib, "steamapps", $"appmanifest_{SteamAppId}.acf");
            if (File.Exists(acfPath))
            {
                try
                {
                    var acf = File.ReadAllText(acfPath);
                    var m = Regex.Match(acf, "\"installdir\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase);
                    if (m.Success)
                    {
                        candidates.Add(Path.Combine(lib, "steamapps", "common", m.Groups[1].Value.Trim()));
                    }
                }
                catch { }
            }
            candidates.Add(Path.Combine(lib, "steamapps", "common", GameFolderName));
        }

        // 3. Scan common Steam library roots across all fixed drives C..Z
        foreach (var drive in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady))
        {
            var root = drive.RootDirectory.FullName;
            var libRoots = new[]
            {
                Path.Combine(root, "Steam"),
                Path.Combine(root, "SteamLibrary"),
                Path.Combine(root, "Program Files (x86)", "Steam"),
                Path.Combine(root, "Program Files", "Steam"),
                Path.Combine(root, "Games", "Steam"),
                Path.Combine(root, "Games", "SteamLibrary"),
                Path.Combine(root, "Jogos", "Steam"),
                Path.Combine(root, "Jogos", "SteamLibrary"),
                Path.Combine(root, "SteamGames")
            };

            foreach (var libRoot in libRoots)
            {
                var common = Path.Combine(libRoot, "steamapps", "common");
                candidates.Add(Path.Combine(common, GameFolderName));
                if (Directory.Exists(common))
                {
                    try
                    {
                        foreach (var sub in Directory.EnumerateDirectories(common, "*FFX*"))
                            candidates.Add(sub);
                    }
                    catch { }
                }
            }
        }

        // Score candidates: exe + data\VBF (score 3) > exe only (score 1)
        string? best = null;
        int bestScore = 0;

        foreach (var path in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            int score = ScoreCandidate(path);
            if (score > bestScore)
            {
                bestScore = score;
                best = path;
                if (bestScore >= 3) break;
            }
        }

        return best;
    }

    private static int ScoreCandidate(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) return 0;
        bool hasExe = File.Exists(Path.Combine(path, "FFX.exe")) || File.Exists(Path.Combine(path, "FFX-2.exe"));
        if (!hasExe) return 0;

        bool hasVbf = File.Exists(Path.Combine(path, "data", "FFX_Data.vbf")) ||
                      File.Exists(Path.Combine(path, "data", "FFX2_Data.vbf"));
        return hasVbf ? 3 : 1;
    }

    public static bool IsValidGameDirectory(string? path) => ScoreCandidate(path) > 0;

    private static void TryAddRegistryInstallLocation(RegistryKey hive, string subKey, List<string> target)
    {
        try
        {
            using var key = hive.OpenSubKey(subKey);
            var loc = key?.GetValue("InstallLocation") as string;
            if (!string.IsNullOrWhiteSpace(loc))
                target.Add(loc.Trim().Trim('"'));
        }
        catch { }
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
