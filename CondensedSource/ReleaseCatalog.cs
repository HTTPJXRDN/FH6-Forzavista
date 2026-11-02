using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ForzavistaFreeRoam;

internal sealed record ReleaseProduct(string Repository, string TagPrefix, string AssetPrefix, string Extension)
{
    internal static ReleaseProduct Forzavista { get; } = new("FH6-Forzavista", "Forzavista", "Forzavista_v", ".exe");
    internal static ReleaseProduct ModTool { get; } = new("Forza-Mod-Tool", "ForzaModTool", "FH6LocalModTool_v", ".zip");
    internal string ReleasePage => $"https://github.com/HTTPJXRDN/{Repository}/releases/latest";
    internal string Api => $"https://api.github.com/repos/HTTPJXRDN/{Repository}/releases/latest";
}
internal sealed record ReleaseAsset(string Name, Uri Url, long Size, string Sha256);
internal sealed record PublishedRelease(ReleaseProduct Product, Version Version, ReleaseAsset? Asset);

internal static class ReleaseCatalog
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(20), MaxResponseContentBufferSize = 1_048_576 };
    internal static Version Installed => Normalize(typeof(ReleaseCatalog).Assembly.GetName().Version ?? new Version(0, 0));
    internal static Version Normalize(Version version) => new(version.Major, version.Minor, Math.Max(0, version.Build), Math.Max(0, version.Revision));
    internal static string Display(Version version) => Normalize(version).ToString(version.Revision > 0 ? 4 : 3);
    internal static bool TryVersion(ReleaseProduct product, string? tag, out Version? version)
    {
        version = null;
        if (tag is null || tag.Length > 120) return false;
        var match = Regex.Match(tag.Trim(), "^(?:" + Regex.Escape(product.TagPrefix) + @")?v?(?<v>\d+\.\d+(?:\.\d+){0,2})$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success || !Version.TryParse(match.Groups["v"].Value, out var parsed)) return false;
        version = Normalize(parsed); return true;
    }
    internal static async Task<PublishedRelease> CheckAsync(ReleaseProduct product, CancellationToken cancellation = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, product.Api);
        request.Headers.UserAgent.ParseAdd("Forzavista/" + Display(Installed));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
        using var response = await Client.SendAsync(request, cancellation).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellation).ConfigureAwait(false));
        return Parse(product, document.RootElement);
    }
    internal static PublishedRelease Parse(ReleaseProduct product, JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("draft", out var draft) || draft.ValueKind != JsonValueKind.False ||
            !root.TryGetProperty("prerelease", out var prerelease) || prerelease.ValueKind != JsonValueKind.False ||
            !root.TryGetProperty("tag_name", out var tag) || tag.ValueKind != JsonValueKind.String || !TryVersion(product, tag.GetString(), out var version))
            throw new InvalidDataException("GitHub did not return a supported published release.");
        var expected = product.AssetPrefix + Display(version!) + product.Extension;
        ReleaseAsset? selected = null;
        bool found = false;
        if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
        foreach (var asset in assets.EnumerateArray())
        {
            if (!asset.TryGetProperty("name", out var name) || name.GetString() != expected) continue;
            if (found) throw new InvalidDataException("GitHub returned duplicate application assets.");
            found = true;
            if (!asset.TryGetProperty("size", out var size) || !size.TryGetInt64(out var bytes) || bytes is < 1 or > 536_870_912 ||
                !asset.TryGetProperty("digest", out var digest) || digest.ValueKind != JsonValueKind.String || !Regex.IsMatch(digest.GetString() ?? "", @"^sha256:[0-9a-fA-F]{64}$") ||
                !asset.TryGetProperty("browser_download_url", out var url) || url.ValueKind != JsonValueKind.String || !Uri.TryCreate(url.GetString(), UriKind.Absolute, out var uri) ||
                uri.Scheme != "https" || !uri.IsDefaultPort || uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0 ||
                !uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) ||
                !uri.AbsolutePath.StartsWith($"/HTTPJXRDN/{product.Repository}/releases/download/", StringComparison.OrdinalIgnoreCase) || Path.GetFileName(uri.AbsolutePath) != expected)
                continue;
            selected = new(expected, uri, bytes, digest.GetString()![7..].ToUpperInvariant());
        }
        return new(product, version!, selected);
    }
}
