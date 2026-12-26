namespace FfxLauncher.Models;

public enum ComponentHealth
{
    Unknown,
    Ok,
    UpdateAvailable,
    Disabled,
    Warning,
    Missing
}

public sealed class DiagnosticResult
{
    public bool GameFound { get; set; }
    public string GameDirectory { get; set; } = "";

    // Steam executables
    public bool FfxExeExists { get; set; }
    public bool Ffx2ExeExists { get; set; }
    public bool OriginalLauncherExists { get; set; }
    public bool WillExeExists { get; set; }
    public string FfxExeSha256 { get; set; } = "";
    public string Ffx2ExeSha256 { get; set; } = "";
    public ComponentHealth SteamBuildHealth { get; set; } = ComponentHealth.Unknown;
    public string SteamBuildMessage { get; set; } = "";

    // External File Loader
    public bool LoaderPresent { get; set; }
    public bool LoaderDisabled { get; set; }
    public string LoaderDllSha256 { get; set; } = "";
    public ComponentHealth LoaderHealth { get; set; } = ComponentHealth.Missing;
    public string LoaderMessage { get; set; } = "";

    // FFX-2 PT-BR
    public int Ffx2ModFileCount { get; set; }
    public string Ffx2DetectedVersion { get; set; } = "Não instalado";
    public ComponentHealth Ffx2Health { get; set; } = ComponentHealth.Missing;
    public string Ffx2Message { get; set; } = "";

    // FFX PT-BR (Tribo Gamer / Central de Traduções)
    public bool FfxTranslatedDetected { get; set; }
    public bool MetamenuTranslatedDetected { get; set; }
    public bool FfxOfficialUninstallerExists { get; set; }
    public long FfxVbfSizeBytes { get; set; }
    public long MetamenuVbfSizeBytes { get; set; }
    public long BackupTotalBytes { get; set; }
    public ComponentHealth FfxHealth { get; set; } = ComponentHealth.Missing;
    public string FfxMessage { get; set; } = "";

    // Launcher Self-Update
    public string CurrentLauncherVersion { get; set; } = "1.0.0";
    public string RemoteLauncherVersion { get; set; } = "1.0.0";
    public bool LauncherUpdateAvailable { get; set; }

    // hook.log
    public string HookLogContent { get; set; } = "";
    public bool HookLogOk { get; set; }

    public bool AnyUpdateAvailable =>
        LauncherUpdateAvailable ||
        Ffx2Health == ComponentHealth.UpdateAvailable ||
        LoaderHealth == ComponentHealth.UpdateAvailable;
}
