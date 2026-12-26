using System.IO;
using System.Reflection;
using FfxLauncher.Models;

namespace FfxLauncher.Services;

public sealed class DiagnosticService
{
    public static string GetCurrentLauncherVersion()
    {
        var v = Assembly.GetExecutingAssembly().GetName().Version;
        return v is null ? "1.0.0" : $"{v.Major}.{v.Minor}.{v.Build}";
    }

    public async Task<DiagnosticResult> InspectAsync(string? gameDir, RemoteManifest manifest, LocalState state, CancellationToken ct = default)
    {
        var res = new DiagnosticResult
        {
            CurrentLauncherVersion = GetCurrentLauncherVersion(),
            RemoteLauncherVersion = manifest.Launcher.Version,
            LauncherUpdateAvailable = ManifestService.IsNewerVersion(manifest.Launcher.Version, GetCurrentLauncherVersion())
        };

        if (string.IsNullOrWhiteSpace(gameDir) || !SteamLocator.IsValidGameDirectory(gameDir))
        {
            res.GameFound = false;
            res.SteamBuildHealth = ComponentHealth.Missing;
            res.SteamBuildMessage = "Pasta do jogo não localizada. Selecione manualmente a pasta do FFX/X-2 HD Remaster.";
            return res;
        }

        res.GameFound = true;
        res.GameDirectory = gameDir;

        var ffxExe = Path.Combine(gameDir, "FFX.exe");
        var ffx2Exe = Path.Combine(gameDir, "FFX-2.exe");
        var origLauncher = Path.Combine(gameDir, "FFX&X-2_LAUNCHER.exe");
        var willExe = Path.Combine(gameDir, "FFX&X-2_Will.exe");

        res.FfxExeExists = File.Exists(ffxExe);
        res.Ffx2ExeExists = File.Exists(ffx2Exe);
        res.OriginalLauncherExists = File.Exists(origLauncher);
        res.WillExeExists = File.Exists(willExe);

        // Compute hashes in parallel
        var loaderDllPath = Path.Combine(gameDir, "modules", "ff10-file-loader.dll");
        var dinputActive = Path.Combine(gameDir, "dinput8.dll");
        var dinputDisabled = Path.Combine(gameDir, "dinput8.dll.disabled");

        var tFfx = HashService.ComputeSha256Async(ffxExe, ct);
        var tFfx2 = HashService.ComputeSha256Async(ffx2Exe, ct);
        var tLoader = HashService.ComputeSha256Async(loaderDllPath, ct);

        await Task.WhenAll(tFfx, tFfx2, tLoader);

        res.FfxExeSha256 = tFfx.Result;
        res.Ffx2ExeSha256 = tFfx2.Result;
        res.LoaderDllSha256 = tLoader.Result;

        // 1. Steam Build Verification
        var ffxMatch = HashService.EqualsHash(res.FfxExeSha256, manifest.SupportedSteamBuild.FfxExeSha256);
        var ffx2Match = HashService.EqualsHash(res.Ffx2ExeSha256, manifest.SupportedSteamBuild.Ffx2ExeSha256);
        if (ffxMatch && ffx2Match)
        {
            res.SteamBuildHealth = ComponentHealth.Ok;
            res.SteamBuildMessage = $"Build Steam compatível verificada ({manifest.SupportedSteamBuild.BuildDate}).";
        }
        else
        {
            res.SteamBuildHealth = ComponentHealth.Warning;
            res.SteamBuildMessage = "Executável Steam diferente da build de referência (" + manifest.SupportedSteamBuild.BuildDate + "). Verifique se há atualização do External File Loader.";
        }

        // 2. External File Loader status
        var hasDinputActive = File.Exists(dinputActive);
        var hasDinputDisabled = !hasDinputActive && File.Exists(dinputDisabled);
        var hasLoaderDll = File.Exists(loaderDllPath);

        res.LoaderPresent = (hasDinputActive || hasDinputDisabled) && hasLoaderDll;
        res.LoaderDisabled = hasDinputDisabled;

        if (!res.LoaderPresent)
        {
            res.LoaderHealth = ComponentHealth.Missing;
            res.LoaderMessage = "External File Loader não instalado.";
        }
        else if (hasDinputDisabled)
        {
            res.LoaderHealth = ComponentHealth.Disabled;
            res.LoaderMessage = "External File Loader pausado (tradução FFX-2 desativada temporariamente).";
        }
        else if (HashService.EqualsHash(res.LoaderDllSha256, manifest.Loader.Ff10FileLoaderSha256))
        {
            res.LoaderHealth = ComponentHealth.Ok;
            res.LoaderMessage = $"External File Loader v{manifest.Loader.Version} verificado (SHA-256 OK).";
        }
        else
        {
            res.LoaderHealth = ComponentHealth.UpdateAvailable;
            res.LoaderMessage = $"Versão desatualizada de ff10-file-loader.dll detectada. Atualize para v{manifest.Loader.Version}!";
        }

        // 3. FFX-2 PT-BR mod files check
        var ffx2ModsDir = Path.Combine(gameDir, "data", "mods", "ffx_ps2", "ffx2");
        if (Directory.Exists(ffx2ModsDir))
        {
            res.Ffx2ModFileCount = Directory.EnumerateFiles(ffx2ModsDir, "*", SearchOption.AllDirectories).Count();
        }

        if (res.Ffx2ModFileCount == 0)
        {
            res.Ffx2Health = ComponentHealth.Missing;
            res.Ffx2DetectedVersion = "Não instalado";
            res.Ffx2Message = "Tradução PT-BR do FFX-2 ainda não instalada.";
        }
        else if (res.LoaderDisabled)
        {
            res.Ffx2Health = ComponentHealth.Disabled;
            res.Ffx2DetectedVersion = state.InstalledFfx2Version ?? manifest.Ffx2Translation.Version;
            res.Ffx2Message = $"{res.Ffx2ModFileCount} arquivos presentes (pausado — clique em Ativar para jogar em PT-BR).";
        }
        else if (res.LoaderHealth == ComponentHealth.UpdateAvailable ||
                 (!string.IsNullOrWhiteSpace(state.InstalledFfx2Version) &&
                  ManifestService.IsNewerVersion(manifest.Ffx2Translation.Version, state.InstalledFfx2Version)))
        {
            res.Ffx2Health = ComponentHealth.UpdateAvailable;
            res.Ffx2DetectedVersion = state.InstalledFfx2Version ?? "Antiga";
            res.Ffx2Message = $"Nova versão v{manifest.Ffx2Translation.Version} disponível para atualização!";
        }
        else if (res.LoaderHealth == ComponentHealth.Ok && res.Ffx2ModFileCount >= 900)
        {
            res.Ffx2Health = ComponentHealth.Ok;
            res.Ffx2DetectedVersion = string.IsNullOrWhiteSpace(state.InstalledFfx2Version)
                ? manifest.Ffx2Translation.Version
                : state.InstalledFfx2Version;
            res.Ffx2Message = $"Instalado e atualizado ({res.Ffx2ModFileCount} arquivos em data\\mods + Loader compatível).";
        }
        else
        {
            res.Ffx2Health = ComponentHealth.Warning;
            res.Ffx2DetectedVersion = state.InstalledFfx2Version ?? "Incompleto";
            res.Ffx2Message = $"Instalação parcial detectada ({res.Ffx2ModFileCount} arquivos). Recomenda-se reinstalar/atualizar.";
        }

        // 4. FFX PT-BR (Tribo Gamer / Central de Traduções) check
        var ffxVbf = Path.Combine(gameDir, "data", "FFX_Data.vbf");
        var metamenuVbf = Path.Combine(gameDir, "data", "metamenu.vbf");
        var uninstaller = Path.Combine(gameDir, "Desinstalador.exe");
        var backupDir = Path.Combine(gameDir, "Backup");

        res.FfxOfficialUninstallerExists = File.Exists(uninstaller);
        if (File.Exists(ffxVbf)) res.FfxVbfSizeBytes = new FileInfo(ffxVbf).Length;
        if (File.Exists(metamenuVbf)) res.MetamenuVbfSizeBytes = new FileInfo(metamenuVbf).Length;

        if (Directory.Exists(backupDir))
        {
            try
            {
                res.BackupTotalBytes = Directory.EnumerateFiles(backupDir, "*", SearchOption.AllDirectories)
                    .Sum(f => new FileInfo(f).Length);
            }
            catch { }
        }

        var vbfChanged = res.FfxVbfSizeBytes > 0 && res.FfxVbfSizeBytes != manifest.SupportedSteamBuild.OriginalFfxVbfSize;
        var metamenuChanged = res.MetamenuVbfSizeBytes > 0 && res.MetamenuVbfSizeBytes != manifest.SupportedSteamBuild.OriginalMetamenuVbfSize;
        res.FfxTranslatedDetected = vbfChanged || (res.FfxOfficialUninstallerExists && res.BackupTotalBytes > 0);
        res.MetamenuTranslatedDetected = metamenuChanged;

        if (res.FfxTranslatedDetected)
        {
            res.FfxHealth = ComponentHealth.Ok;
            var menuNote = res.MetamenuTranslatedDetected ? " + menu inicial traduzido" : "";
            var bkpNote = res.BackupTotalBytes > 0
                ? $" (Backup: {res.BackupTotalBytes / (1024.0 * 1024.0 * 1024.0):F1} GB)"
                : "";
            res.FfxMessage = $"Tradução Tribo Gamer / Central de Traduções detectada{menuNote}{bkpNote}.";
        }
        else
        {
            res.FfxHealth = ComponentHealth.Missing;
            res.FfxMessage = "FFX_Data.vbf original em inglês. Baixe o pacote da Central de Traduções e instale por aqui.";
        }

        // 5. hook.log inspection
        var hookLog = Path.Combine(gameDir, "hook.log");
        if (File.Exists(hookLog))
        {
            try
            {
                res.HookLogContent = await File.ReadAllTextAsync(hookLog, ct);
                res.HookLogOk = res.HookLogContent.Contains("ff10-file-loader.dll", StringComparison.OrdinalIgnoreCase) &&
                                !res.HookLogContent.Contains("failed", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                res.HookLogContent = "(Não foi possível ler hook.log no momento)";
            }
        }
        else
        {
            res.HookLogContent = "(hook.log ainda não gerado — será criado assim que o jogo for aberto com o Loader ativo)";
        }

        return res;
    }
}
