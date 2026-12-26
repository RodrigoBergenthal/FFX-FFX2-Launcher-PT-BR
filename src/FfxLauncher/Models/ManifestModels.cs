using System.Text.Json.Serialization;

namespace FfxLauncher.Models;

public sealed class RemoteManifest
{
    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; set; } = 2;

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("launcher")]
    public LauncherManifestInfo Launcher { get; set; } = new();

    [JsonPropertyName("supportedSteamBuild")]
    public SupportedSteamBuildInfo SupportedSteamBuild { get; set; } = new();

    [JsonPropertyName("loader")]
    public LoaderManifestInfo Loader { get; set; } = new();

    [JsonPropertyName("unifiedTranslation")]
    public UnifiedTranslationManifestInfo UnifiedTranslation { get; set; } = new();

    // Kept for backward compatibility with v1.0.0 clients reading manifest.json
    [JsonPropertyName("ffx2Translation")]
    public Ffx2ManifestInfo Ffx2Translation { get; set; } = new();

    [JsonPropertyName("ffxTranslation")]
    public FfxManifestInfo FfxTranslation { get; set; } = new();
}

public sealed class LauncherManifestInfo
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "2.0.0";

    [JsonPropertyName("releaseNotes")]
    public string ReleaseNotes { get; set; } = "";

    [JsonPropertyName("downloadUrl")]
    public string DownloadUrl { get; set; } = "";

    [JsonPropertyName("releasePageUrl")]
    public string ReleasePageUrl { get; set; } = "";

    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = "";
}

public sealed class SupportedSteamBuildInfo
{
    [JsonPropertyName("buildDate")]
    public string BuildDate { get; set; } = "2026-09-10";

    [JsonPropertyName("ffxExeSha256")]
    public string FfxExeSha256 { get; set; } = "";

    [JsonPropertyName("ffx2ExeSha256")]
    public string Ffx2ExeSha256 { get; set; } = "";

    [JsonPropertyName("originalFfxVbfSize")]
    public long OriginalFfxVbfSize { get; set; } = 20701622962;

    [JsonPropertyName("originalMetamenuVbfSize")]
    public long OriginalMetamenuVbfSize { get; set; } = 21709755;
}

public sealed class LoaderManifestInfo
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    [JsonPropertyName("ff10FileLoaderSha256")]
    public string Ff10FileLoaderSha256 { get; set; } = "";

    [JsonPropertyName("dinput8Sha256")]
    public string Dinput8Sha256 { get; set; } = "";

    [JsonPropertyName("simpleLogSha256")]
    public string SimpleLogSha256 { get; set; } = "";

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = "";
}

public sealed class UnifiedTranslationManifestInfo
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "2.0";

    [JsonPropertyName("releaseNotes")]
    public string ReleaseNotes { get; set; } = "";

    [JsonPropertyName("downloadUrl")]
    public string DownloadUrl { get; set; } = "";

    [JsonPropertyName("releasePageUrl")]
    public string ReleasePageUrl { get; set; } = "";

    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = "";

    [JsonPropertyName("sizeBytes")]
    public long SizeBytes { get; set; } = 18625080;

    [JsonPropertyName("expectedFfxFiles")]
    public int ExpectedFfxFiles { get; set; } = 933;

    [JsonPropertyName("expectedFfx2Files")]
    public int ExpectedFfx2Files { get; set; } = 1151;

    [JsonPropertyName("expectedTotalModFiles")]
    public int ExpectedTotalModFiles { get; set; } = 2084;
}

public sealed class Ffx2ManifestInfo
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    [JsonPropertyName("releaseNotes")]
    public string ReleaseNotes { get; set; } = "";

    [JsonPropertyName("downloadUrl")]
    public string DownloadUrl { get; set; } = "";

    [JsonPropertyName("releasePageUrl")]
    public string ReleasePageUrl { get; set; } = "";

    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = "";

    [JsonPropertyName("expectedModFileCount")]
    public int ExpectedModFileCount { get; set; } = 1151;
}

public sealed class FfxManifestInfo
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    [JsonPropertyName("officialPageUrl")]
    public string OfficialPageUrl { get; set; } = "";

    [JsonPropertyName("archivePassword")]
    public string ArchivePassword { get; set; } = "";

    [JsonPropertyName("knownTranslatedFfxVbfSize")]
    public long KnownTranslatedFfxVbfSize { get; set; }

    [JsonPropertyName("knownTranslatedMetamenuVbfSize")]
    public long KnownTranslatedMetamenuVbfSize { get; set; }

    [JsonPropertyName("credits")]
    public string Credits { get; set; } = "";

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = "";
}
