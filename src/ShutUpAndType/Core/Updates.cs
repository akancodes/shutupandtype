using System.Security.Cryptography;
using System.Text.Json;

namespace ShutUpAndType.Core;

public sealed record ReleaseEntry(string Version, string Url, string Sha256, long Size, string Notes);

public enum UpdateDecision { None, Wait, Install }

/// <summary>
/// Self-update from the project's latest GitHub release (its Windows file). The app lives in the tray all day, so it
/// updates itself. A newer version installs only while nothing is going on (no recording, nothing being transcribed,
/// no meeting), and only a file whose size and SHA-256 match what GitHub says about it; the old exe stays in place
/// until the new one is in.
/// </summary>
public static class Updates
{
    public const string LatestUrl = "https://api.github.com/repos/akancodes/shutupandtype/releases/latest";
    public const string WindowsAsset = "shutupandtype-windows.exe";
    /// <summary>The only place an update may come from: this project's own release files.</summary>
    public const string FilesPrefix = "https://github.com/akancodes/shutupandtype/releases/download/";

    /// <summary>The Windows file of a release, from GitHub's JSON for it; null when it has none that can be trusted.</summary>
    public static ReleaseEntry? Find(string releaseJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(releaseJson);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            if (Bool(root, "draft") || Bool(root, "prerelease")) return null;
            var version = Str(root, "tag_name");
            if (version is null || !root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array) return null;
            foreach (var asset in assets.EnumerateArray())
            {
                if (asset.ValueKind != JsonValueKind.Object || Str(asset, "name") != WindowsAsset) continue;
                var url = Str(asset, "browser_download_url");
                var digest = Str(asset, "digest");
                if (url is null || !url.StartsWith(FilesPrefix, StringComparison.Ordinal)) return null;
                if (digest is null || !digest.StartsWith("sha256:", StringComparison.Ordinal)) return null;
                if (!asset.TryGetProperty("size", out var size) || !size.TryGetInt64(out var n)) return null;
                return new ReleaseEntry(version.TrimStart('v', 'V'), url, digest["sha256:".Length..], n, Str(root, "body") ?? "");
            }
            return null;
        }
        catch (JsonException) { return null; }
    }

    static bool Bool(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    public static bool IsNewer(string remote, string local) =>
        Parse(remote) is { } r && Parse(local) is { } l && r > l;

    static Version? Parse(string v)
    {
        v = v.Trim().TrimStart('v', 'V');
        int dash = v.IndexOfAny(new[] { '-', '+' });
        if (dash >= 0) v = v[..dash];
        return Version.TryParse(v, out var parsed) ? new Version(parsed.Major, parsed.Minor, Math.Max(0, parsed.Build)) : null;
    }

    public static bool Verify(string path, string sha256, long size)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length != size) return false;
            using var file = File.OpenRead(path);
            return string.Equals(Convert.ToHexStringLower(SHA256.HashData(file)), sha256, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    public static UpdateDecision Decide(ReleaseEntry? e, string local, bool busy)
    {
        if (e is null || !IsNewer(e.Version, local)) return UpdateDecision.None;
        return busy ? UpdateDecision.Wait : UpdateDecision.Install;
    }

    /// <summary>
    /// A running exe can be renamed but not overwritten: current → current.old, then the download is copied in. If the
    /// copy fails the old name is put back. True when the new file is in place.
    /// </summary>
    public static bool Swap(string current, string downloaded, Func<string, string, bool> rename, Func<string, string, bool> copy)
    {
        var old = current + ".old";
        if (!rename(current, old)) return false;
        if (copy(downloaded, current)) return true;
        rename(old, current);
        return false;
    }
}
