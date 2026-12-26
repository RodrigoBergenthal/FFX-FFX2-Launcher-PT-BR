namespace FfxLauncher.Models;

public enum InstallStatus
{
    GameNotFound,
    NotInstalled,
    InstalledUpToDate,
    UpdateAvailable,
    NeedsRepair,
    SteamMismatch
}

public sealed class DiagnosticResult
{
    public bool GameFound { get; set; }
    public string GameDirectory { get; set; } = "";

    public string CurrentAppVersion { get; set; } = "2.0.0";
    public string RemoteAppVersion { get; set; } = "2.0.0";
    public bool AppUpdateAvailable { get; set; }

    public bool SteamBuildMatched { get; set; }
    public bool LoaderActiveAndValid { get; set; }
    public bool LoaderDisabled { get; set; }
    public bool LegacyVbfBackupDetected { get; set; }
    public long LegacyBackupBytes { get; set; }

    public int FfxModFileCount { get; set; }
    public int Ffx2ModFileCount { get; set; }
    public int TotalModFileCount => FfxModFileCount + Ffx2ModFileCount;

    public string InstalledPackVersion { get; set; } = "";
    public string RemotePackVersion { get; set; } = "2.0";
    public bool PackUpdateAvailable { get; set; }

    public InstallStatus OverallStatus { get; set; } = InstallStatus.NotInstalled;
    public string Headline { get; set; } = "";
    public string Detail { get; set; } = "";
}
