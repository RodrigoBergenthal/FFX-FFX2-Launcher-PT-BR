using System.Diagnostics;
using System.IO;
using System.Net.Http;
using FfxLauncher.Models;

namespace FfxLauncher.Services;

public sealed class SelfUpdateService
{
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("FFX-FFX2-Launcher-PTBR/1.0");
        return c;
    }

    public async Task DownloadAndApplyUpdateAsync(
        LauncherManifestInfo info,
        IProgress<(double Percent, string Status)> progress,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(info.DownloadUrl))
            throw new InvalidOperationException("URL de atualização do Launcher não configurada no manifesto.");

        var currentExe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(currentExe) || !File.Exists(currentExe))
            throw new InvalidOperationException("Não foi possível localizar o executável atual do Launcher.");

        var tempDir = Path.Combine(Path.GetTempPath(), "FFX-Launcher-SelfUpdate");
        Directory.CreateDirectory(tempDir);
        var newExePath = Path.Combine(tempDir, $"FFX-FFX2-Launcher-PTBR-{info.Version}.exe");

        progress.Report((5, $"Baixando Launcher v{info.Version}..."));
        using (var resp = await Http.GetAsync(info.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct))
        {
            resp.EnsureSuccessStatusCode();
            var total = resp.Content.Headers.ContentLength ?? -1L;
            await using var input = await resp.Content.ReadAsStreamAsync(ct);
            await using var output = new FileStream(newExePath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);
            var buffer = new byte[81920];
            long readTotal = 0;
            int read;
            while ((read = await input.ReadAsync(buffer, ct)) > 0)
            {
                await output.WriteAsync(buffer.AsMemory(0, read), ct);
                readTotal += read;
                if (total > 0)
                    progress.Report((5 + (readTotal * 80.0 / total), $"Baixando Launcher v{info.Version}... {readTotal * 100.0 / total:F0}%"));
            }
        }

        if (!string.IsNullOrWhiteSpace(info.Sha256) &&
            !info.Sha256.Equals("PENDING_RELEASE_SHA256", StringComparison.OrdinalIgnoreCase))
        {
            progress.Report((90, "Validando SHA-256 da nova versão..."));
            var actual = await HashService.ComputeSha256Async(newExePath, ct);
            if (!HashService.EqualsHash(actual, info.Sha256))
            {
                try { File.Delete(newExePath); } catch { }
                throw new InvalidDataException(
                    $"SHA-256 inválido no download do Launcher!\nEsperado: {info.Sha256}\nRecebido: {actual}");
            }
        }

        progress.Report((96, "Preparando substituição segura e reinicialização..."));
        var pid = Environment.ProcessId;
        var scriptPath = Path.Combine(tempDir, "apply_update.cmd");
        var script =
            "@echo off\r\n" +
            ":wait\r\n" +
            $"tasklist /FI \"PID eq {pid}\" 2>NUL | find /I \"{pid}\" >NUL\r\n" +
            "if not errorlevel 1 (\r\n" +
            "  timeout /t 1 /nobreak >NUL\r\n" +
            "  goto wait\r\n" +
            ")\r\n" +
            $"copy /Y \"{newExePath}\" \"{currentExe}\" >NUL\r\n" +
            $"start \"\" \"{currentExe}\"\r\n" +
            $"del /F /Q \"{newExePath}\" >NUL 2>&1\r\n" +
            "del /F /Q \"%~f0\" >NUL 2>&1\r\n";

        await File.WriteAllTextAsync(scriptPath, script, ct);

        Process.Start(new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c \"{scriptPath}\"",
            UseShellExecute = false,
            CreateNoWindow = true
        });
    }
}
