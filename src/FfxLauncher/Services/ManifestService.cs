using System.Net.Http;
using System.Text.Json;
using FfxLauncher.Models;

namespace FfxLauncher.Services;

public sealed class ManifestService
{
    public const string DefaultManifestUrl =
        "https://raw.githubusercontent.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR/main/manifest.json";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("FFX-FFX2-Launcher-PTBR/1.0");
        client.DefaultRequestHeaders.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue { NoCache = true };
        return client;
    }

    public async Task<(RemoteManifest Manifest, bool FromRemote, string StatusMessage)> FetchAsync(CancellationToken ct = default)
    {
        try
        {
            // Cache-busting query ensures GitHub raw CDN returns fresh updates immediately
            var url = $"{DefaultManifestUrl}?t={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
            using var resp = await Http.GetAsync(url, ct);
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadAsStringAsync(ct);
            var parsed = JsonSerializer.Deserialize<RemoteManifest>(json);
            if (parsed is not null)
            {
                return (parsed, true, $"Manifesto online sincronizado ({parsed.UpdatedAt}).");
            }
        }
        catch (Exception ex)
        {
            return (CreateFallbackManifest(), false, $"Modo offline (usando referência local): {ex.Message}");
        }

        return (CreateFallbackManifest(), false, "Usando manifesto de referência embutido.");
    }

    public static RemoteManifest CreateFallbackManifest() => new()
    {
        SchemaVersion = 1,
        UpdatedAt = "2026-12-26T20:00:00Z",
        Launcher = new LauncherManifestInfo
        {
            Version = "1.0.0",
            ReleaseNotes = "Versão inicial do Launcher Unificado PT-BR.",
            DownloadUrl = "https://github.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR/releases/download/v1.0.0/FFX-FFX2-Launcher-PTBR.exe",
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
            Notes = "External File Loader atualizado para o patch Steam de 10/09/2026."
        },
        Ffx2Translation = new Ffx2ManifestInfo
        {
            Version = "1.2",
            ReleaseNotes = "Tradução completa do FFX-2 HD Remaster + Last Mission com External File Loader atualizado.",
            DownloadUrl = "https://github.com/RodrigoBergenthal/FFX-2-Traducao-PT-BR/releases/download/v1.2/FFX-2-Traducao-PT-BR-v1.2.zip",
            ReleasePageUrl = "https://github.com/RodrigoBergenthal/FFX-2-Traducao-PT-BR/releases/tag/v1.2",
            Sha256 = "FE2CB87B577FF263F38E5F4277CCFFDB03FDC73FD7C9F49E9F32B3F3EC959266",
            ExpectedModFileCount = 1151
        },
        FfxTranslation = new FfxManifestInfo
        {
            Version = "1.2 (Tribo Gamer / Central de Traduções)",
            OfficialPageUrl = "https://www.centraldetraducoes.net.br/2017/04/traducao-do-final-fantasy-x-hd-remaster-pc.html",
            ArchivePassword = "centraldetraducoes.net.br",
            KnownTranslatedFfxVbfSize = 20800492437,
            KnownTranslatedMetamenuVbfSize = 36982389,
            Credits = "Tribo Gamer / Central de Traduções (Rhadamants, Heero Yui, Sergio-F, Brtraducoes, TyAgO-ExTrEmE)",
            Notes = "Instalador oficial distribuído pela Central de Traduções."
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
