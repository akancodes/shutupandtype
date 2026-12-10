using System.Text.Json;
using NAudio.CoreAudioApi;

namespace ShutUpAndType;

/// <summary>
/// Turns other apps down while recording and back up afterwards, through each app's own volume
/// slider in the Windows mixer, so system volume and shutupandtype's own sounds stay as they are.
///
/// What was changed is written to disk first: if shutupandtype dies mid-recording, the next start puts it back.
/// </summary>
sealed class Ducker
{
    static readonly string StatePath = Path.Combine(Paths.Dir, "ducked.json");
    readonly object _gate = new();
    Dictionary<string, float>? _saved;
    Task _work = Task.CompletedTask;

    /// <param name="spare">An app left as it is: the call meeting notes are recording, which must stay loud enough to hear.</param>
    public void Duck(double level, string? spare = null)
    {
        lock (_gate) _work = _work.ContinueWith(_ => DuckNow((float)level, spare), TaskScheduler.Default);
    }

    public void Restore()
    {
        lock (_gate) _work = _work.ContinueWith(_ => RestoreNow(), TaskScheduler.Default);
    }

    /// <summary>On quit: put everything back before the process goes.</summary>
    public void RestoreAndWait(TimeSpan timeout)
    {
        Task work;
        lock (_gate) work = _work = _work.ContinueWith(_ => RestoreNow(), TaskScheduler.Default);
        work.Wait(timeout);
    }

    /// <summary>Puts back what a crashed run left turned down.</summary>
    public static void RecoverFromCrash()
    {
        if (!File.Exists(StatePath)) return;
        try
        {
            var saved = JsonSerializer.Deserialize<Dictionary<string, float>>(File.ReadAllText(StatePath));
            if (saved is not null) Apply(saved, fade: false);
            Log.Write($"Restored the volume of {saved?.Count ?? 0} apps left turned down by a previous run.");
        }
        catch (Exception e) { Log.Write($"Volume recovery failed: {e.Message}"); }
        try { File.Delete(StatePath); } catch (IOException) { }
    }

    void DuckNow(float level, string? spare)
    {
        if (_saved is not null) return;
        try
        {
            using var all = new Sessions();
            var saved = new Dictionary<string, float>();
            var playing = new List<(AudioSessionControl session, float volume)>();
            int self = Environment.ProcessId;
            foreach (var session in all.List)
            {
                if (session.GetProcessID == self || session.IsSystemSoundsSession) continue;
                if (session.State != NAudio.CoreAudioApi.Interfaces.AudioSessionState.AudioSessionStateActive) continue;
                if (spare is not null && ProcessName((int)session.GetProcessID) is { } name && Core.MeetingNotes.IsApp(name, spare)) continue;
                float volume = session.SimpleAudioVolume.Volume;
                if (volume <= volume * level + 0.001f) continue;
                saved[session.GetSessionInstanceIdentifier] = volume;
                playing.Add((session, volume));
            }
            if (saved.Count == 0) return;
            // On disk before touching anything, so a crash cannot leave the music quiet for good.
            File.WriteAllText(StatePath, JsonSerializer.Serialize(saved));
            _saved = saved;
            foreach (var (session, volume) in playing)
            {
                try { session.SimpleAudioVolume.Volume = volume * level; }
                catch (Exception e) { Log.Write($"One app could not be turned down: {e.Message}"); }
            }
        }
        catch (Exception e) { Log.Write($"Turning other apps down failed: {e.Message}"); }
    }

    void RestoreNow()
    {
        var saved = _saved;
        _saved = null;
        if (saved is null) return;
        bool all;
        try { all = Apply(saved, fade: true); }
        catch (Exception e)
        {
            Log.Write($"Turning other apps back up failed: {e.Message}");
            all = false;
        }
        // Kept when something did not come back, so the next start tries again.
        if (all) try { File.Delete(StatePath); } catch (IOException) { }
    }

    /// <summary>True when every app that is still there got its volume back.</summary>
    static bool Apply(Dictionary<string, float> saved, bool fade)
    {
        using var all = new Sessions();
        var sessions = all.List.Where(s => Try(() => saved.ContainsKey(s.GetSessionInstanceIdentifier))).ToList();
        var from = sessions.Select(s => { try { return s.SimpleAudioVolume.Volume; } catch { return 0f; } }).ToList();
        var failed = new bool[sessions.Count];
        int steps = fade ? 8 : 1;
        for (int step = 1; step <= steps; step++)
        {
            for (int i = 0; i < sessions.Count; i++)
            {
                if (failed[i]) continue;
                try
                {
                    float to = saved[sessions[i].GetSessionInstanceIdentifier];
                    sessions[i].SimpleAudioVolume.Volume = from[i] + (to - from[i]) * step / steps;
                }
                catch (Exception e)
                {
                    failed[i] = true;
                    Log.Write($"One app's volume could not be put back: {e.Message}");
                }
            }
            if (step < steps) Thread.Sleep(30);
        }
        return !failed.Any(f => f);
    }

    static bool Try(Func<bool> f)
    {
        try { return f(); }
        catch { return false; }
    }

    static string? ProcessName(int pid)
    {
        try
        {
            using var p = System.Diagnostics.Process.GetProcessById(pid);
            return p.ProcessName;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return null; }
    }

    /// <summary>
    /// Every app's audio session on every active speaker, and what it took to read them, let go of together: reading
    /// a session manager registers for its notifications, so holding on to it would add two per device per dictation.
    /// </summary>
    sealed class Sessions : IDisposable
    {
        readonly MMDeviceEnumerator _enumerator = new();
        readonly List<MMDevice> _devices = new();
        public readonly List<AudioSessionControl> List = new();

        public Sessions()
        {
            foreach (var device in _enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            {
                _devices.Add(device);
                try
                {
                    var sessions = device.AudioSessionManager.Sessions;
                    for (int i = 0; i < sessions.Count; i++) List.Add(sessions[i]);
                }
                catch (Exception e) { Log.Write($"A speaker's apps could not be read: {e.Message}"); }
            }
        }

        public void Dispose()
        {
            foreach (var s in List) try { s.Dispose(); } catch { }
            foreach (var d in _devices)
            {
                try { d.AudioSessionManager.Dispose(); } catch { }
                try { d.Dispose(); } catch { }
            }
            _enumerator.Dispose();
        }
    }
}
