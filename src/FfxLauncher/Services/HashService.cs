using System.IO;
using System.Security.Cryptography;

namespace FfxLauncher.Services;

public static class HashService
{
    public static async Task<string> ComputeSha256Async(string filePath, CancellationToken ct = default)
    {
        if (!File.Exists(filePath)) return "";
        await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1024 * 128, true);
        var hash = await SHA256.HashDataAsync(stream, ct);
        return Convert.ToHexString(hash);
    }

    public static bool EqualsHash(string? a, string? b)
    {
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return false;
        return string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
