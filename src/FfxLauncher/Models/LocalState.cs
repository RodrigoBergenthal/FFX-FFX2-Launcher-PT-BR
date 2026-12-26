using System.IO;
using System.Text.Json;

namespace FfxLauncher.Models;

public sealed class LocalState
{
    public string? GameDirectory { get; set; }
    public string? InstalledUnifiedVersion { get; set; }
    public DateTime? LastUpdateCheckUtc { get; set; }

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
        catch { }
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
        catch { }
    }
}
