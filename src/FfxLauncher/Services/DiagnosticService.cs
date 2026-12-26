using System.IO;
using System.Reflection;
using FfxLauncher.Models;

namespace FfxLauncher.Services;

public sealed class DiagnosticService
{
    public static string GetCurrentAppVersion()
    {
        var v = Assembly.GetExecutingAssembly().GetName().Version;
        return v is null ? "2.0.0" : $"{v.Major}.{v.Minor}.{v.Build}";
    }

    public async Task<DiagnosticResult> InspectAsync(string? gameDir, RemoteManifest manifest, LocalState state, CancellationToken ct = default)
    {
        var currentVer = GetCurrentAppVersion();
        var res = new DiagnosticResult
        {
            CurrentAppVersion = currentVer,
            RemoteAppVersion = manifest.Launcher.Version,
            AppUpdateAvailable = ManifestService.IsNewerVersion(manifest.Launcher.Version, currentVer),
            RemotePackVersion = manifest.UnifiedTranslation.Version,
            InstalledPackVersion = state.InstalledUnifiedVersion ?? ""
        };

        if (string.IsNullOrWhiteSpace(gameDir) || !SteamLocator.IsValidGameDirectory(gameDir))
        {
            res.GameFound = false;
            res.OverallStatus = InstallStatus.GameNotFound;
            res.Headline = "Pasta do jogo não encontrada";
            res.Detail = "Verifique se FINAL FANTASY X/X-2 HD Remaster está instalado pela Steam.";
            return res;
        }

        res.GameFound = true;
        res.GameDirectory = gameDir;

        var ffxExe = Path.Combine(gameDir, "FFX.exe");
        var ffx2Exe = Path.Combine(gameDir, "FFX-2.exe");
        var dinputActive = Path.Combine(gameDir, "dinput8.dll");
        var dinputDisabled = Path.Combine(gameDir, "dinput8.dll.disabled");
        var simpleLog = Path.Combine(gameDir, "simpleLog.dll");
        var loaderDll = Path.Combine(gameDir, "modules", "ff10-file-loader.dll");

        var tFfx = HashService.ComputeSha256Async(ffxExe, ct);
        var tFfx2 = HashService.ComputeSha256Async(ffx2Exe, ct);
        var tDinput = HashService.ComputeSha256Async(dinputActive, ct);
        var tSimple = HashService.ComputeSha256Async(simpleLog, ct);
        var tLoader = HashService.ComputeSha256Async(loaderDll, ct);

        await Task.WhenAll(tFfx, tFfx2, tDinput, tSimple, tLoader);

        var ffxMatch = HashService.EqualsHash(tFfx.Result, manifest.SupportedSteamBuild.FfxExeSha256);
        var ffx2Match = HashService.EqualsHash(tFfx2.Result, manifest.SupportedSteamBuild.Ffx2ExeSha256);
        res.SteamBuildMatched = ffxMatch && ffx2Match;

        res.LoaderDisabled = !File.Exists(dinputActive) && File.Exists(dinputDisabled);
        res.LoaderActiveAndValid =
            File.Exists(dinputActive) &&
            File.Exists(simpleLog) &&
            File.Exists(loaderDll) &&
            HashService.EqualsHash(tDinput.Result, manifest.Loader.Dinput8Sha256) &&
            HashService.EqualsHash(tSimple.Result, manifest.Loader.SimpleLogSha256) &&
            HashService.EqualsHash(tLoader.Result, manifest.Loader.Ff10FileLoaderSha256);

        // Count installed files in data\mods for both games
        var ffxModsA = Path.Combine(gameDir, "data", "mods", "ffx_ps2", "ffx");
        var ffxModsB = Path.Combine(gameDir, "data", "mods", "ffx_data");
        var ffx2ModsA = Path.Combine(gameDir, "data", "mods", "ffx_ps2", "ffx2");
        var ffx2ModsB = Path.Combine(gameDir, "data", "mods", "ffx-2_data");

        int ffxCount = 0;
        if (Directory.Exists(ffxModsA)) ffxCount += Directory.EnumerateFiles(ffxModsA, "*", SearchOption.AllDirectories).Count();
        if (Directory.Exists(ffxModsB)) ffxCount += Directory.EnumerateFiles(ffxModsB, "*", SearchOption.AllDirectories).Count();
        res.FfxModFileCount = ffxCount;

        int ffx2Count = 0;
        if (Directory.Exists(ffx2ModsA)) ffx2Count += Directory.EnumerateFiles(ffx2ModsA, "*", SearchOption.AllDirectories).Count();
        if (Directory.Exists(ffx2ModsB)) ffx2Count += Directory.EnumerateFiles(ffx2ModsB, "*", SearchOption.AllDirectories).Count();
        res.Ffx2ModFileCount = ffx2Count;

        // Check if legacy 20 GB VBF backup still exists
        var backupVbf = Path.Combine(gameDir, "Backup", "data", "FFX_Data.vbf");
        if (File.Exists(backupVbf))
        {
            res.LegacyVbfBackupDetected = true;
            try
            {
                res.LegacyBackupBytes = Directory.EnumerateFiles(Path.Combine(gameDir, "Backup"), "*", SearchOption.AllDirectories)
                    .Sum(f => new FileInfo(f).Length);
            }
            catch { }
        }

        bool hasBothGamesFiles =
            res.FfxModFileCount >= (manifest.UnifiedTranslation.ExpectedFfxFiles - 5) &&
            res.Ffx2ModFileCount >= (manifest.UnifiedTranslation.ExpectedFfx2Files - 5);

        bool hasAnyInstalled = res.TotalModFileCount > 0 || File.Exists(dinputActive) || res.LoaderDisabled;

        res.PackUpdateAvailable = hasBothGamesFiles && (
            !res.LoaderActiveAndValid ||
            (!string.IsNullOrWhiteSpace(state.InstalledUnifiedVersion) &&
             ManifestService.IsNewerVersion(manifest.UnifiedTranslation.Version, state.InstalledUnifiedVersion)));

        if (!res.SteamBuildMatched)
        {
            res.OverallStatus = InstallStatus.SteamMismatch;
            res.Headline = "Nova build da Steam detectada";
            res.Detail = $"Build de referência: {manifest.SupportedSteamBuild.BuildDate}. Clique em 'Verificar Atualização' para checar novo patch.";
        }
        else if (!hasAnyInstalled)
        {
            res.OverallStatus = InstallStatus.NotInstalled;
            res.Headline = "Pronto para instalar (FFX + FFX-2)";
            res.Detail = "1 clique aplica a tradução nos dois jogos (~18 MB) sem modificar os arquivos VBF.";
        }
        else if (res.AppUpdateAvailable || res.PackUpdateAvailable)
        {
            res.OverallStatus = InstallStatus.UpdateAvailable;
            res.Headline = res.AppUpdateAvailable
                ? $"Nova versão do instalador disponível (v{res.RemoteAppVersion})"
                : $"Atualização da tradução disponível (v{res.RemotePackVersion})";
            res.Detail = "Clique em 'Verificar Atualização' ou 'Instalar' para atualizar agora.";
        }
        else if (res.LoaderActiveAndValid && hasBothGamesFiles)
        {
            res.OverallStatus = InstallStatus.InstalledUpToDate;
            var verLabel = string.IsNullOrWhiteSpace(state.InstalledUnifiedVersion)
                ? manifest.UnifiedTranslation.Version
                : state.InstalledUnifiedVersion;
            res.Headline = $"FFX + FFX-2 PT-BR v{verLabel} ativos";
            res.Detail = $"{res.TotalModFileCount:N0} arquivos verificados (SHA-256 OK) · Abra o jogo normalmente pela Steam.";
        }
        else
        {
            res.OverallStatus = InstallStatus.NeedsRepair;
            res.Headline = "Instalação incompleta ou pausada";
            res.Detail = $"FFX: {res.FfxModFileCount} arquivos · FFX-2: {res.Ffx2ModFileCount} arquivos · Clique em 'Reparar' para corrigir.";
        }

        return res;
    }
}
