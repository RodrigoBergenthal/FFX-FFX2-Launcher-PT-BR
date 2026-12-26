using System.Net.Http;
using System.Text.Json;
using FfxLauncher.Models;

namespace FfxLauncher.Services;

public sealed class ManifestService
{
    public const string ApiManifestUrl =
        "https://api.github.com/repos/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR/contents/manifest.json";

    public const string DefaultManifestUrl =
        "https://raw.githubusercontent.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR/main/manifest.json";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("FFX-FFX2-Traducao-PTBR/2.0.1");
        client.DefaultRequestHeaders.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue { NoCache = true };
        return client;
    }

    public async Task<(RemoteManifest Manifest, bool FromRemote, string StatusMessage)> FetchAsync(CancellationToken ct = default)
    {
        Exception? lastError = null;

        // 1. Try GitHub API raw media type first (instant updates, zero Fastly CDN lag)
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, ApiManifestUrl);
            req.Headers.Accept.ParseAdd("application/vnd.github.raw+json");
            using var resp = await Http.SendAsync(req, ct);
            if (resp.IsSuccessStatusCode)
            {
                var json = await resp.Content.ReadAsStringAsync(ct);
                var parsed = JsonSerializer.Deserialize<RemoteManifest>(json);
                if (parsed is not null && !string.IsNullOrWhiteSpace(parsed.UnifiedTranslation?.DownloadUrl))
                    return (parsed, true, "Conectado ao GitHub");
            }
        }
        catch (Exception ex) { lastError = ex; }

        // 2. Fallback to raw.githubusercontent.com
        try
        {
            var url = $"{DefaultManifestUrl}?t={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
            using var resp = await Http.GetAsync(url, ct);
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadAsStringAsync(ct);
            var parsed = JsonSerializer.Deserialize<RemoteManifest>(json);
            if (parsed is not null && !string.IsNullOrWhiteSpace(parsed.UnifiedTranslation?.DownloadUrl))
                return (parsed, true, "Conectado ao GitHub");
        }
        catch (Exception ex) { lastError = ex; }

        return (CreateFallbackManifest(), false, lastError is null ? "Referência local" : $"Offline ({lastError.Message})");
    }

    public static RemoteManifest CreateFallbackManifest() => new()
    {
        SchemaVersion = 2,
        UpdatedAt = "2026-12-26T20:30:00Z",
        Launcher = new LauncherManifestInfo
        {
            Version = "2.0.0",
            ReleaseNotes = "Visual renovado no estilo Final Fantasy X com 3 botões diretos (Instalar, Reparar, Verificar Atualização) e pacote unificado otimizado de 17,8 MB para FFX + FFX-2 sem modificar arquivos VBF.",
            DownloadUrl = "https://github.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR/releases/download/v2.0.0/FFX-FFX2-Launcher-PTBR.exe",
            ReleasePageUrl = "https://github.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR/releases/latest",
            Sha256 = ""
        },
        SupportedSteamBuild = new SupportedSteamBuildInfo
        {
            BuildDate = "2026-09-10",
            FfxExeSha256 = "0537B2A1047F3266E73495CD4E35F63F0777F4231D417699F979954686DA686D",
            Ffx2ExeSha256 = "6EA7F142F129A43BDAEA7EAABDA4477A9057E60D12FDAE367530C63E9A14CD69",
            OriginalFfxVbfSize = 20701622962,
            OriginalMetamenuVbfSize = 21709755
        },
        Loader = new LoaderManifestInfo
        {
            Version = "1.1.2-steam-2026-09-10",
            Ff10FileLoaderSha256 = "A9FF3A657D15E0DCDAA8C05FD274A70F9E0DF595C6A799244DE9740F0ACB207A",
            Dinput8Sha256 = "F46FA3BDD8FD3DEEB1A3CC32DA2927346F88C4410D92100056E5E3FB886E8E3C",
            SimpleLogSha256 = "CED4BFA774850EEA4CC513A7D19F87EADED87414F40B9204541438A173CABE2D",
            Notes = "External File Loader compatível com FFX.exe e FFX-2.exe (build Steam 10/09/2026)."
        },
        UnifiedTranslation = new UnifiedTranslationManifestInfo
        {
            Version = "2.0",
            ReleaseNotes = "Pacote unificado otimizado (17,8 MB): Final Fantasy X PT-BR (933 arquivos) + Final Fantasy X-2 & Last Mission PT-BR (1.151 arquivos) + External File Loader via data\\mods sem alterar os arquivos VBF.",
            DownloadUrl = "https://github.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR/releases/download/v2.0.0/FFX-FFX2-Traducao-PTBR-v2.0.zip",
            ReleasePageUrl = "https://github.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR/releases/tag/v2.0.0",
            Sha256 = "FC66B635939DD25BA773B8B2577504A52E73666EA397275918B85E2EAC5772B4",
            SizeBytes = 18625080,
            ExpectedFfxFiles = 933,
            ExpectedFfx2Files = 1151,
            ExpectedTotalModFiles = 2084
        }
    };

    public static bool IsNewerVersion(string? remote, string? local)
    {
        if (string.IsNullOrWhiteSpace(remote)) return false;
        if (string.IsNullOrWhiteSpace(local)) return true;

        var rClean = CleanVersion(remote);
        var lClean = CleanVersion(local);

        if (Version.TryParse(rClean, out var rv) && Version.TryParse(lClean, out var lv))
            return rv > lv;

        return !string.Equals(remote.Trim(), local.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static string CleanVersion(string v)
    {
        var s = v.Trim().TrimStart('v', 'V');
        var dash = s.IndexOf('-');
        if (dash > 0) s = s[..dash];
        var parts = s.Split('.');
        return parts.Length switch
        {
            1 => $"{parts[0]}.0.0",
            2 => $"{parts[0]}.{parts[1]}.0",
            _ => s
        };
    }
}
