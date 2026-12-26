using System.Diagnostics;
using System.IO;

namespace FfxLauncher.Services;

public static class GameLaunchService
{
    public const string SteamAppId = "359870";

    public static void LaunchExecutable(string gameDir, string exeName)
    {
        var fullPath = Path.Combine(gameDir, exeName);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"Executável não encontrado: {exeName}", fullPath);

        var psi = new ProcessStartInfo
        {
            FileName = fullPath,
            WorkingDirectory = gameDir,
            UseShellExecute = false
        };
        psi.Environment["SteamAppId"] = SteamAppId;
        psi.Environment["SteamGameId"] = SteamAppId;
        Process.Start(psi);
    }

    public static void LaunchViaSteam()
    {
        OpenUrl($"steam://rungameid/{SteamAppId}");
    }

    public static void OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        Process.Start(new ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        });
    }

    public static void OpenFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) return;
        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"\"{path}\"",
            UseShellExecute = true
        });
    }
}
