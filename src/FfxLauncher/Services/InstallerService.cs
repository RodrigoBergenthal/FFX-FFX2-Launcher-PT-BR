using System.IO;
using System.IO.Compression;
using System.Net.Http;
using FfxLauncher.Models;

namespace FfxLauncher.Services;

public sealed class InstallerService
{
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("FFX-FFX2-Traducao-PTBR/2.0");
        return c;
    }

    public async Task InstallOrRepairUnifiedAsync(
        string gameDir,
        UnifiedTranslationManifestInfo packInfo,
        LocalState state,
        bool cleanModsFirst,
        IProgress<(double Percent, string Status)> progress,
        CancellationToken ct = default)
    {
        if (!SteamLocator.IsValidGameDirectory(gameDir))
            throw new InvalidOperationException("Diretório do jogo inválido.");

        var tempDir = Path.Combine(Path.GetTempPath(), "FFX-PTBR-Unified-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        var zipPath = Path.Combine(tempDir, "pack.zip");
        var extractDir = Path.Combine(tempDir, "extracted");

        try
        {
            progress.Report((5, $"Baixando pacote unificado FFX + FFX-2 v{packInfo.Version}..."));
            await DownloadFileAsync(packInfo.DownloadUrl, zipPath, p =>
            {
                progress.Report((5 + p * 0.55, $"Baixando FFX + FFX-2 PT-BR v{packInfo.Version}... {p:F0}%"));
            }, ct);

            progress.Report((64, "Verificando integridade SHA-256..."));
            if (!string.IsNullOrWhiteSpace(packInfo.Sha256))
            {
                var actualHash = await HashService.ComputeSha256Async(zipPath, ct);
                if (!HashService.EqualsHash(actualHash, packInfo.Sha256))
                {
                    throw new InvalidDataException(
                        $"Falha na verificação SHA-256!\nEsperado: {packInfo.Sha256}\nRecebido: {actualHash}");
                }
            }

            progress.Report((72, "Extraindo tradução otimizada..."));
            await Task.Run(() => ZipFile.ExtractToDirectory(zipPath, extractDir, overwriteFiles: true), ct);

            var payloadRoot = FindPayloadRoot(extractDir)
                ?? throw new InvalidDataException("Estrutura inválida no pacote ZIP da tradução.");

            progress.Report((84, cleanModsFirst
                ? "Reparando loader e restaurando arquivos de FFX e FFX-2..."
                : "Aplicando FFX + FFX-2 PT-BR em data\\mods..."));

            await Task.Run(() =>
            {
                // Remove disabled loader marker if present
                var disabledDinput = Path.Combine(gameDir, "dinput8.dll.disabled");
                if (File.Exists(disabledDinput)) File.Delete(disabledDinput);

                if (cleanModsFirst)
                {
                    DeleteDirectoryIfExists(Path.Combine(gameDir, "data", "mods", "ffx_ps2", "ffx"));
                    DeleteDirectoryIfExists(Path.Combine(gameDir, "data", "mods", "ffx_ps2", "ffx2"));
                    DeleteDirectoryIfExists(Path.Combine(gameDir, "data", "mods", "ffx_data"));
                    DeleteDirectoryIfExists(Path.Combine(gameDir, "data", "mods", "ffx-2_data"));
                }

                var allowedRootFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "dinput8.dll",
                    "simpleLog.dll",
                    "hook.ini"
                };

                foreach (var file in Directory.EnumerateFiles(payloadRoot, "*", SearchOption.TopDirectoryOnly))
                {
                    var name = Path.GetFileName(file);
                    if (!allowedRootFiles.Contains(name)) continue;
                    File.Copy(file, Path.Combine(gameDir, name), overwrite: true);
                }

                CopySubdirectoryIfExists(payloadRoot, gameDir, "modules");
                CopySubdirectoryIfExists(payloadRoot, gameDir, Path.Combine("data", "mods"));
            }, ct);

            state.InstalledUnifiedVersion = packInfo.Version;
            state.Save();

            progress.Report((100, $"FFX + FFX-2 PT-BR v{packInfo.Version} prontos! Abra o jogo pela Steam."));
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { }
        }
    }

    public static void UninstallUnified(string gameDir, LocalState state)
    {
        var loaderFiles = new[]
        {
            "dinput8.dll",
            "dinput8.dll.disabled",
            "simpleLog.dll",
            "hook.ini",
            "hook.log",
            Path.Combine("modules", "ff10-file-loader.dll")
        };

        foreach (var rel in loaderFiles)
        {
            var full = Path.Combine(gameDir, rel);
            if (File.Exists(full)) File.Delete(full);
        }

        DeleteDirectoryIfExists(Path.Combine(gameDir, "data", "mods", "ffx_ps2", "ffx"));
        DeleteDirectoryIfExists(Path.Combine(gameDir, "data", "mods", "ffx_ps2", "ffx2"));
        DeleteDirectoryIfExists(Path.Combine(gameDir, "data", "mods", "ffx_data"));
        DeleteDirectoryIfExists(Path.Combine(gameDir, "data", "mods", "ffx-2_data"));

        TryDeleteIfEmpty(Path.Combine(gameDir, "data", "mods", "ffx_ps2"));
        TryDeleteIfEmpty(Path.Combine(gameDir, "data", "mods"));
        TryDeleteIfEmpty(Path.Combine(gameDir, "modules"));

        state.InstalledUnifiedVersion = null;
        state.Save();
    }

    public static void RestoreLegacyVbfBackupIfPresent(string gameDir)
    {
        var bkpFfx = Path.Combine(gameDir, "Backup", "data", "FFX_Data.vbf");
        var bkpMeta = Path.Combine(gameDir, "Backup", "data", "metamenu.vbf");
        if (File.Exists(bkpFfx))
            File.Move(bkpFfx, Path.Combine(gameDir, "data", "FFX_Data.vbf"), overwrite: true);
        if (File.Exists(bkpMeta))
            File.Move(bkpMeta, Path.Combine(gameDir, "data", "metamenu.vbf"), overwrite: true);

        DeleteDirectoryIfExists(Path.Combine(gameDir, "Backup"));
        var uninst = Path.Combine(gameDir, "Desinstalador.exe");
        if (File.Exists(uninst)) File.Delete(uninst);
        var ico = Path.Combine(gameDir, "Icone.ico");
        if (File.Exists(ico)) File.Delete(ico);
    }

    private static string? FindPayloadRoot(string dir)
    {
        if (File.Exists(Path.Combine(dir, "dinput8.dll")) || Directory.Exists(Path.Combine(dir, "data", "mods")))
            return dir;

        foreach (var sub in Directory.EnumerateDirectories(dir))
        {
            if (File.Exists(Path.Combine(sub, "dinput8.dll")) || Directory.Exists(Path.Combine(sub, "data", "mods")))
                return sub;
        }
        return null;
    }

    private static void CopySubdirectoryIfExists(string srcRoot, string dstRoot, string relDir)
    {
        var srcDir = Path.Combine(srcRoot, relDir);
        if (!Directory.Exists(srcDir)) return;

        foreach (var file in Directory.EnumerateFiles(srcDir, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(srcRoot, file);
            var dest = Path.Combine(dstRoot, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(file, dest, overwrite: true);
        }
    }

    private static void DeleteDirectoryIfExists(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, recursive: true);
    }

    private static void TryDeleteIfEmpty(string dir)
    {
        try
        {
            if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any())
                Directory.Delete(dir);
        }
        catch { }
    }

    private static async Task DownloadFileAsync(string url, string destPath, Action<double> onPercent, CancellationToken ct)
    {
        using var resp = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();
        var total = resp.Content.Headers.ContentLength ?? -1L;

        await using var input = await resp.Content.ReadAsStreamAsync(ct);
        await using var output = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);

        var buffer = new byte[81920];
        long readTotal = 0;
        int read;
        while ((read = await input.ReadAsync(buffer, ct)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, read), ct);
            readTotal += read;
            if (total > 0)
                onPercent(Math.Min(100.0, readTotal * 100.0 / total));
        }
    }
}
