using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using ShutUpAndType.Core;

namespace ShutUpAndType;

/// <summary>
/// Keeps shutupandtype.exe current from the latest GitHub release (the rules are in Core/Updates.cs): reads the
/// release with an ETag, downloads a newer shutupandtype.exe next to the running
/// one, checks size and SHA-256, swaps it in by renames and restarts. The old process then watches the new one for
/// up to 90 s and puts itself back if the new version crashes or never reports a healthy minute.
/// </summary>
sealed class Updater : IDisposable
{
    readonly HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(10) }; // 50 MB on a slow line takes a while
    string? _etag;
    ReleaseEntry? _entry;

    public static Version Current => typeof(Updater).Assembly.GetName().Version ?? new Version(0, 0, 0);
    public static string CurrentText => Current.ToString(3);
    static string Exe => Environment.ProcessPath ?? throw new InvalidOperationException("The exe's path is unknown.");
    static string Staged => Exe + ".new";

    /// <summary>The latest release's Windows file (newer or not), or null when it has none shutupandtype can use.</summary>
    public async Task<ReleaseEntry?> CheckAsync(CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, Updates.LatestUrl);
        req.Headers.Accept.ParseAdd("application/vnd.github+json");
        req.Headers.UserAgent.ParseAdd($"shutupandtype-Windows/{CurrentText}");
        if (_etag is not null) req.Headers.IfNoneMatch.Add(new EntityTagHeaderValue(_etag));
        using var res = await _http.SendAsync(req, ct);
        if (res.StatusCode == HttpStatusCode.NotModified) return _entry;
        res.EnsureSuccessStatusCode();
        _entry = Updates.Find(await res.Content.ReadAsStringAsync(ct));
        _etag = res.Headers.ETag?.Tag;
        return _entry;
    }

    /// <summary>The verified download's path, or null (nothing is left behind).</summary>
    public async Task<string?> DownloadAsync(ReleaseEntry e, CancellationToken ct)
    {
        var path = Staged;
        try
        {
            if (Updates.Verify(path, e.Sha256, e.Size)) return path; // an earlier download that waited
            using (var res = await _http.GetAsync(e.Url, HttpCompletionOption.ResponseHeadersRead, ct))
            {
                res.EnsureSuccessStatusCode();
                await using var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
                await res.Content.CopyToAsync(file, ct);
            }
            if (Updates.Verify(path, e.Sha256, e.Size)) return path;
            Log.Write($"Update {e.Version} refused: size or SHA-256 does not match the release.");
        }
        catch (Exception x) when (x is HttpRequestException or IOException or TaskCanceledException or UnauthorizedAccessException)
        {
            Log.Write($"Update {e.Version} download failed: {x.Message}");
        }
        TryDelete(path);
        return null;
    }

    const string HealthyEvent = @"Local\shutupandtype.UpdateHealthy";
    const string QuittingEvent = @"Local\shutupandtype.UpdateQuitting";
    const int HealthyAfterMs = 60_000, WatchMs = 90_000;
    static readonly string FailedPath = Path.Combine(Paths.Dir, "update-failed.txt");
    static readonly HashSet<string> FailedThisSession = new();

    /// <summary>The new process this one started; Program watches it after the UI has gone (see WatchNewVersion).</summary>
    public static Process? Started { get; private set; }
    static EventWaitHandle? _healthy, _quitting;
    static string? _startedVersion;

    /// <summary>A version that crashed or went silent here is not installed again: remembered in a file, and for this
    /// session in memory (passed on with --failed-version when the rolled-back exe starts), in case the file could
    /// not be written.</summary>
    public static bool Failed(string version)
    {
        if (FailedThisSession.Contains(version)) return true;
        try { return File.Exists(FailedPath) && File.ReadAllText(FailedPath).Trim() == version; }
        catch (IOException) { return false; }
    }

    public static void RememberFailed(string version)
    {
        if (!string.IsNullOrEmpty(version)) FailedThisSession.Add(version);
    }

    /// <summary>This version quits cleanly (he quit, signed out, Windows shuts down): the old process watching it
    /// must not take that for a failure.</summary>
    public static void SayQuitting()
    {
        try
        {
            using var e = EventWaitHandle.OpenExisting(QuittingEvent);
            e.Set();
        }
        catch (WaitHandleCannotBeOpenedException) { }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>Swaps the download in and starts it. False: the old exe is in place and keeps running.</summary>
    public static bool InstallAndRestart(string staged, string version, bool openWindow)
    {
        var exe = Exe;
        bool swapped = Updates.Swap(exe, staged,
            rename: (a, b) => Try(() => File.Move(a, b, overwrite: true)),
            copy: (a, b) => Try(() => File.Copy(a, b, overwrite: false)));
        if (!swapped)
        {
            Log.Write("Update not installed: the swap failed, the old exe stays.");
            TryDelete(staged);
            return false;
        }
        try
        {
            _healthy = new EventWaitHandle(false, EventResetMode.ManualReset, HealthyEvent);
            _quitting = new EventWaitHandle(false, EventResetMode.ManualReset, QuittingEvent);
            var args = $"--updated-from {CurrentText}" + (openWindow ? "" : " --background");
            Started = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false });
            _startedVersion = version;
            Log.Write($"Update {version} installed, restarting from {CurrentText}; the old exe stays until the new one ran a minute.");
            return true;
        }
        catch (Exception e) when (e is Win32Exception or IOException)
        {
            Log.Write($"The new exe would not start ({e.Message}); putting the old one back.");
            Try(() => File.Move(exe, staged, overwrite: true));
            Try(() => File.Move(exe + ".old", exe));
            TryDelete(staged);
            return false;
        }
    }

    /// <summary>
    /// Runs in the old process after its UI has gone and its single-instance mutex is free: watches the new version
    /// for up to 90 s (Core/UpdateHealth.cs decides). Only a crash, or silence while it still runs past the window,
    /// rolls back: the new exe goes aside as .bad, the old one comes back under its name and starts again, and that
    /// version is not installed again. A clean exit (exit code 0, or it said it was quitting) keeps the update.
    /// </summary>
    public static void WatchNewVersion()
    {
        var p = Started;
        var healthy = _healthy;
        var quitting = _quitting;
        if (p is null || healthy is null || quitting is null) return;
        var deadline = Environment.TickCount64 + WatchMs;
        HealthVerdict verdict;
        while (true)
        {
            bool isHealthy = healthy.WaitOne(500);
            bool exited = p.HasExited;
            verdict = UpdateHealth.Verdict(isHealthy, quitting.WaitOne(0), exited, exited ? p.ExitCode : 0, Environment.TickCount64 >= deadline);
            if (verdict != HealthVerdict.Wait) break;
        }
        if (verdict == HealthVerdict.Keep)
        {
            Log.Write($"The new version {_startedVersion} is kept.");
            return;
        }
        Log.Write($"The new version {_startedVersion} crashed or went silent: rolling back to {CurrentText}.");
        try { if (!p.HasExited) p.Kill(); } catch (Exception e) when (e is InvalidOperationException or Win32Exception) { }
        RollBack();
    }

    static void RollBack()
    {
        var exe = Exe.EndsWith(".old", StringComparison.OrdinalIgnoreCase) ? Exe[..^4] : Exe;
        var old = exe + ".old";
        var bad = exe + ".bad";
        if (!File.Exists(old))
        {
            Log.Write($"Rollback impossible: {old} is gone; the new version stays.");
            return;
        }
        if (!Try(() => File.Move(exe, bad, overwrite: true))) return;
        if (!Try(() => File.Move(old, exe)))
        {
            Try(() => File.Move(bad, exe)); // never leave no shutupandtype.exe at all
            return;
        }
        var version = _startedVersion ?? "";
        RememberFailed(version);
        if (!Try(() => File.WriteAllText(FailedPath, version)))
            Log.Write($"Could not write {FailedPath}: version {version} is skipped this session only.");
        try { Process.Start(new ProcessStartInfo(exe, $"--background --failed-version {version}") { UseShellExecute = false })?.Dispose(); }
        catch (Exception e) when (e is Win32Exception or IOException) { Log.Write($"Restart after rollback failed: {e.Message}"); }
    }

    /// <summary>In the new version: after a healthy minute, tell the old process and delete what the update left.</summary>
    public static async Task ConfirmHealthyAsync()
    {
        await Task.Delay(HealthyAfterMs);
        try
        {
            using var e = EventWaitHandle.OpenExisting(HealthyEvent);
            e.Set();
        }
        catch (WaitHandleCannotBeOpenedException) { }
        await CleanUpAsync();
    }

    /// <summary>Deletes what an update left behind. The old process may still be quitting, so it retries for a while.</summary>
    public static async Task CleanUpAsync()
    {
        TryDelete(Exe + ".bad");
        TryDelete(Staged);
        var old = Exe + ".old";
        for (int i = 0; i < 20 && File.Exists(old); i++)
        {
            if (TryDelete(old)) break;
            await Task.Delay(500);
        }
    }

    static bool Try(Action a)
    {
        try
        {
            a();
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Write($"Update file step failed: {e.Message}");
            return false;
        }
    }

    static bool TryDelete(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    public void Dispose() => _http.Dispose();
}
