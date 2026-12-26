using System.IO;
using System.Text.Json;

namespace FfxLauncher.Models;

public sealed class LocalState
{
    public string? GameDirectory { get; set; }
    public string? InstalledFfx2Version { get; set; }
    public DateTime? LastUpdateCheckUtc { get; set; }
    public bool AutoCheckUpdatesOnStartup { get; set; } = true;
    public bool LaunchViaSteamProtocol { get; set; } = false;
    public List<string> InstalledFfx2Files { get; set; } = new();

    private static string StateFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FFX-FFX2-Launcher-PTBR",
        "state.json");

    public static LocalState Load()
    {
        try
        {
            if (File.Exists(StateFilePath))
            {
                var json = File.ReadAllText(StateFilePath);
                return JsonSerializer.Deserialize<LocalState>(json) ?? new LocalState();
            }
        }
        catch
        {
            // Return fresh state on corrupted config
        }
        return new LocalState();
    }

    public void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(StateFilePath)!;
            Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(StateFilePath, json);
        }
        catch
        {
            // Non-fatal
        }
    }
}
