using System.Security.Cryptography;
using ShutUpAndType.Core;
using Xunit;


/// <summary>Review focus 5: a bad update never replaces the running program.</summary>
public class UpdaterTests
{
    [Fact]
    public void FindReadsTheLatestRelease()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "release.json"));
        var e = Updates.Find(json);
        Assert.NotNull(e);
        Assert.Equal("1.0.0", e!.Version);
        Assert.Equal("https://github.com/akancodes/shutupandtype/releases/download/v1.0.0/shutupandtype-windows.exe", e.Url);
        Assert.Equal(new string('a', 64), e.Sha256);
        Assert.Equal(52306739, e.Size);
        Assert.Equal("The first public release.", e.Notes);
        Assert.Null(Updates.Find("garbage"));
        Assert.Null(Updates.Find("[]"));
        Assert.Null(Updates.Find("{\"tag_name\":\"v1.0.0\",\"assets\":[]}")); // no Windows file
        // A draft or a pre-release is never installed.
        Assert.Null(Updates.Find(json.Replace("\"draft\": false", "\"draft\": true")));
        Assert.Null(Updates.Find(json.Replace("\"prerelease\": false", "\"prerelease\": true")));
        // Without GitHub's SHA-256 there is nothing to check the download against.
        Assert.Null(Updates.Find(json.Replace("sha256:aaaa", "md5:aaaa")));
        // Only this project's own release files.
        Assert.Null(Updates.Find(json.Replace("https://github.com/akancodes/shutupandtype/releases/download/v1.0.0/shutupandtype-windows.exe", "https://evil.example/shutupandtype-windows.exe")));
        Assert.Null(Updates.Find(json.Replace("https://github.com/akancodes/shutupandtype/releases/download/v1.0.0/shutupandtype-windows.exe", "http://github.com/akancodes/shutupandtype/releases/download/v1.0.0/shutupandtype-windows.exe")));
        Assert.Null(Updates.Find(json.Replace("https://github.com/akancodes/shutupandtype/releases/download/v1.0.0/shutupandtype-windows.exe", "https://github.com/someone/shutupandtype/releases/download/v1.0.0/shutupandtype-windows.exe")));
        Assert.Equal("https://api.github.com/repos/akancodes/shutupandtype/releases/latest", Updates.LatestUrl);
    }

    [Theory]
    [InlineData("0.1.1", "0.1.0", true)]
    [InlineData("0.2.0", "0.1.9", true)]
    [InlineData("0.10.0", "0.9.0", true)]
    [InlineData("1.0.0", "0.99.99", true)]
    [InlineData("0.1.0", "0.1.0", false)]
    [InlineData("0.1.0", "0.2.0", false)]
    [InlineData("v0.2.0", "0.1.0", true)]
    [InlineData("nonsense", "0.1.0", false)]
    public void IsNewerComparesVersions(string remote, string local, bool newer)
    {
        Assert.Equal(newer, Updates.IsNewer(remote, local));
    }

    [Fact]
    public void VerifyChecksSizeAndHash()
    {
        var path = Path.GetTempFileName();
        var bytes = new byte[1000];
        new Random(1).NextBytes(bytes);
        File.WriteAllBytes(path, bytes);
        var sha = Convert.ToHexStringLower(SHA256.HashData(bytes));
        Assert.True(Updates.Verify(path, sha, 1000));
        Assert.True(Updates.Verify(path, sha.ToUpperInvariant(), 1000));
        Assert.False(Updates.Verify(path, sha, 999));
        bytes[500] ^= 1;
        File.WriteAllBytes(path, bytes);
        Assert.False(Updates.Verify(path, sha, 1000));
        Assert.False(Updates.Verify(path + ".missing", sha, 1000));
        File.Delete(path);
    }

    [Fact]
    public void DecideWaitsWhileBusy()
    {
        var newer = new ReleaseEntry("0.2.0", "u", "s", 1, "");
        Assert.Equal(UpdateDecision.Install, Updates.Decide(newer, "0.1.0", busy: false));
        Assert.Equal(UpdateDecision.Wait, Updates.Decide(newer, "0.1.0", busy: true));
        Assert.Equal(UpdateDecision.None, Updates.Decide(new ReleaseEntry("0.1.0", "u", "s", 1, ""), "0.1.0", busy: false));
        Assert.Equal(UpdateDecision.None, Updates.Decide(null, "0.1.0", busy: false));
    }

    [Fact]
    public void SwapWithAFailingCopyLeavesTheOriginal()
    {
        var names = new HashSet<string> { "shutupandtype.exe", "shutupandtype.exe.new" };
        bool Rename(string a, string b)
        {
            if (!names.Remove(a)) return false;
            names.Add(b);
            return true;
        }
        Assert.False(Updates.Swap("shutupandtype.exe", "shutupandtype.exe.new", Rename, (_, _) => false));
        Assert.Contains("shutupandtype.exe", names);
        Assert.DoesNotContain("shutupandtype.exe.old", names);

        // a rename that fails changes nothing either
        Assert.False(Updates.Swap("shutupandtype.exe", "shutupandtype.exe.new", (_, _) => false, (_, _) => true));
        Assert.Contains("shutupandtype.exe", names);

        // and a good one puts the new file in, the old one beside it
        bool Copy(string a, string b)
        {
            names.Add(b);
            return true;
        }
        Assert.True(Updates.Swap("shutupandtype.exe", "shutupandtype.exe.new", Rename, Copy));
        Assert.Contains("shutupandtype.exe", names);
        Assert.Contains("shutupandtype.exe.old", names);
    }
}
