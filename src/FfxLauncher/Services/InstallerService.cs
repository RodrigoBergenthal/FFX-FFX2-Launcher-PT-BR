using System.Diagnostics;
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
        c.DefaultRequestHeaders.UserAgent.ParseAdd("FFX-FFX2-Launcher-PTBR/1.0");
        return c;
    }

    public async Task InstallOrUpdateFfx2Async(
        string gameDir,
        Ffx2ManifestInfo ffx2Info,
        LocalState state,
        IProgress<(double Percent, string Status)> progress,
        CancellationToken ct = default)
    {
        if (!SteamLocator.IsValidGameDirectory(gameDir))
            throw new InvalidOperationException("Diretório do jogo inválido.");

        var tempDir = Path.Combine(Path.GetTempPath(), "FFX-Launcher-Update-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        var zipPath = Path.Combine(tempDir, "ffx2-ptbr.zip");
        var extractDir = Path.Combine(tempDir, "extracted");

        try
        {
            progress.Report((5, $"Baixando FFX-2 PT-BR v{ffx2Info.Version} do GitHub..."));
            await DownloadFileAsync(ffx2Info.DownloadUrl, zipPath, p =>
            {
                progress.Report((5 + p * 0.55, $"Baixando pacote v{ffx2Info.Version}... {p:F0}%"));
            }, ct);

            progress.Report((62, "Validando integridade SHA-256 do pacote..."));
            if (!string.IsNullOrWhiteSpace(ffx2Info.Sha256))
            {
                var actualHash = await HashService.ComputeSha256Async(zipPath, ct);
                if (!HashService.EqualsHash(actualHash, ffx2Info.Sha256))
                {
                    throw new InvalidDataException(
                        $"Falha na verificação SHA-256!\nEsperado: {ffx2Info.Sha256}\nRecebido: {actualHash}");
                }
            }

            progress.Report((70, "Extraindo arquivos da tradução..."));
            await Task.Run(() => ZipFile.ExtractToDirectory(zipPath, extractDir, overwriteFiles: true), ct);

            // Detect payload root (either root of zip or a single nested folder containing dinput8.dll / data)
            var payloadRoot = FindPayloadRoot(extractDir);
            if (payloadRoot is null)
                throw new InvalidDataException("Estrutura inesperada no pacote ZIP (dinput8.dll ou data\\mods não encontrados).");

            progress.Report((82, "Copiando External File Loader e arquivos de tradução para a pasta do jogo..."));
            var installedFiles = new List<string>();

            // Remove disabled flag if previously paused
            var disabledDinput = Path.Combine(gameDir, "dinput8.dll.disabled");
            if (File.Exists(disabledDinput)) File.Delete(disabledDinput);

            await Task.Run(() =>
            {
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
                    var dest = Path.Combine(gameDir, name);
                    File.Copy(file, dest, overwrite: true);
                    installedFiles.Add(name);
                }

                CopySubdirectoryIfExists(payloadRoot, gameDir, "modules", installedFiles);
                CopySubdirectoryIfExists(payloadRoot, gameDir, Path.Combine("data", "mods"), installedFiles);
            }, ct);

            state.InstalledFfx2Version = ffx2Info.Version;
            state.InstalledFfx2Files = installedFiles;
            state.Save();

            progress.Report((100, $"FFX-2 PT-BR v{ffx2Info.Version} instalado com sucesso ({installedFiles.Count} arquivos)!"));
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { }
        }
    }

    public static void ToggleFfx2Enabled(string gameDir, bool enable)
    {
        var active = Path.Combine(gameDir, "dinput8.dll");
        var disabled = Path.Combine(gameDir, "dinput8.dll.disabled");

        if (enable)
        {
            if (File.Exists(disabled) && !File.Exists(active))
                File.Move(disabled, active);
        }
        else
        {
            if (File.Exists(active))
            {
                if (File.Exists(disabled)) File.Delete(disabled);
                File.Move(active, disabled);
            }
        }
    }

    public static void UninstallFfx2(string gameDir, LocalState state)
    {
        // Only remove External File Loader + FFX-2 mod folder (never touch FFX_Data.vbf, FFX2_Data.vbf or Tribo Gamer files)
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

        var ffx2ModDir = Path.Combine(gameDir, "data", "mods", "ffx_ps2", "ffx2");
        if (Directory.Exists(ffx2ModDir))
            Directory.Delete(ffx2ModDir, recursive: true);

        // Clean empty parent directories if nothing else uses data\mods or modules
        TryDeleteIfEmpty(Path.Combine(gameDir, "data", "mods", "ffx_ps2"));
        TryDeleteIfEmpty(Path.Combine(gameDir, "data", "mods"));
        TryDeleteIfEmpty(Path.Combine(gameDir, "modules"));

        state.InstalledFfx2Version = null;
        state.InstalledFfx2Files.Clear();
        state.Save();
    }

    public async Task LaunchFfxOfficialPackageAsync(
        string selectedFilePath,
        FfxManifestInfo ffxInfo,
        IProgress<(double Percent, string Status)> progress,
        CancellationToken ct = default)
    {
        var ext = Path.GetExtension(selectedFilePath).ToLowerInvariant();
        string installerExe;
        string workingDir;
        string? tempDirToClean = null;

        if (ext == ".exe")
        {
            installerExe = selectedFilePath;
            workingDir = Path.GetDirectoryName(selectedFilePath)!;
            var encFile = Path.Combine(workingDir, "traducao.enc");
            if (!File.Exists(encFile))
            {
                throw new FileNotFoundException(
                    "O arquivo 'traducao.enc' precisa estar na mesma pasta do instalador.\n" +
                    "Você também pode selecionar diretamente o arquivo .rar baixado da Central de Traduções!",
                    encFile);
            }
        }
        else if (ext == ".rar" || ext == ".zip" || ext == ".7z")
        {
            progress.Report((20, "Extraindo pacote oficial da Central de Traduções..."));
            tempDirToClean = Path.Combine(Path.GetTempPath(), "FFX-TriboGamer-" + Guid.NewGuid().ToString("N")[..8]);
            Directory.CreateDirectory(tempDirToClean);

            if (ext == ".zip")
            {
                await Task.Run(() => ZipFile.ExtractToDirectory(selectedFilePath, tempDirToClean, true), ct);
            }
            else
            {
                var extractor = FindSevenZipOrUnrar();
                if (extractor is null)
                {
                    throw new InvalidOperationException(
                        "Para extrair arquivos .rar diretamente, instale o 7-Zip ou WinRAR — ou extraia o .rar manualmente (senha: " +
                        ffxInfo.ArchivePassword + ") e selecione o arquivo .exe extraído.");
                }

                var args = extractor.EndsWith("7z.exe", StringComparison.OrdinalIgnoreCase)
                    ? $"x -y -p{ffxInfo.ArchivePassword} \"-o{tempDirToClean}\" \"{selectedFilePath}\""
                    : $"x -y -p{ffxInfo.ArchivePassword} \"{selectedFilePath}\" \"{tempDirToClean}\\\"";

                var proc = Process.Start(new ProcessStartInfo
                {
                    FileName = extractor,
                    Arguments = args,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }) ?? throw new InvalidOperationException("Não foi possível iniciar o extrator.");

                await proc.WaitForExitAsync(ct);
                if (proc.ExitCode != 0)
                    throw new InvalidOperationException($"Falha ao extrair o arquivo compactado (código {proc.ExitCode}). Verifique se a senha é '{ffxInfo.ArchivePassword}'.");
            }

            var foundExe = Directory.EnumerateFiles(tempDirToClean, "*.exe", SearchOption.AllDirectories)
                .FirstOrDefault(f => Path.GetFileName(f).Contains("Instalador", StringComparison.OrdinalIgnoreCase))
                ?? Directory.EnumerateFiles(tempDirToClean, "*.exe", SearchOption.AllDirectories).FirstOrDefault();

            if (foundExe is null)
                throw new FileNotFoundException("Nenhum executável de instalador encontrado dentro do pacote selecionado.");

            installerExe = foundExe;
            workingDir = Path.GetDirectoryName(foundExe)!;
        }
        else
        {
            throw new NotSupportedException("Selecione o arquivo .rar baixado da Central de Traduções ou o .exe do instalador.");
        }

        try
        {
            progress.Report((60, "Abrindo instalador oficial do FFX PT-BR (confirme o UAC do Windows)..."));
            var proc = Process.Start(new ProcessStartInfo
            {
                FileName = installerExe,
                WorkingDirectory = workingDir,
                UseShellExecute = true
            });

            if (proc is not null)
            {
                progress.Report((80, "Aguardando a conclusão do instalador oficial do FFX..."));
                await proc.WaitForExitAsync(ct);
            }

            progress.Report((100, "Instalador oficial encerrado. Atualizando diagnóstico..."));
        }
        finally
        {
            if (tempDirToClean is not null)
            {
                try { Directory.Delete(tempDirToClean, true); } catch { }
            }
        }
    }

    public static async Task RunFfxOfficialUninstallerAsync(string gameDir, CancellationToken ct = default)
    {
        var uninstaller = Path.Combine(gameDir, "Desinstalador.exe");
        if (!File.Exists(uninstaller))
            throw new FileNotFoundException("Desinstalador oficial do FFX não encontrado na pasta do jogo.", uninstaller);

        var proc = Process.Start(new ProcessStartInfo
        {
            FileName = uninstaller,
            WorkingDirectory = gameDir,
            UseShellExecute = true
        });
        if (proc is not null)
            await proc.WaitForExitAsync(ct);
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

    private static void CopySubdirectoryIfExists(string srcRoot, string dstRoot, string relDir, List<string> tracked)
    {
        var srcDir = Path.Combine(srcRoot, relDir);
        if (!Directory.Exists(srcDir)) return;

        foreach (var file in Directory.EnumerateFiles(srcDir, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(srcRoot, file);
            var dest = Path.Combine(dstRoot, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(file, dest, overwrite: true);
            tracked.Add(rel);
        }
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

    private static string? FindSevenZipOrUnrar()
    {
        var candidates = new[]
        {
            @"C:\Program Files\7-Zip\7z.exe",
            @"C:\Program Files (x86)\7-Zip\7z.exe",
            @"C:\Program Files\WinRAR\UnRAR.exe",
            @"C:\Program Files (x86)\WinRAR\UnRAR.exe"
        };
        return candidates.FirstOrDefault(File.Exists);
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
