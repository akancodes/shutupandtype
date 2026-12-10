using System.Buffers.Binary;
using ShutUpAndType.Core;
using NAudio.Wave;

namespace ShutUpAndType;

/// <summary>Records 16 kHz mono 16-bit audio, the format speech models are trained on, so uploads stay small.</summary>
sealed class Recorder : IDisposable
{
    public const int SampleRate = 16000;

    /// <summary>Set by --fake-mic: a WAV file plays the part of the microphone (win-01 has no audio devices).</summary>
    public static string? FakeMicPath;

    readonly WaveInEvent? _wave;
    readonly FakeMic? _fake;
    readonly MemoryStream _pcm = new();
    readonly object _lock = new();
    readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    Exception? _error;

    public Recorder(string microphone)
    {
        if (FakeMicPath is not null)
        {
            _fake = new FakeMic(FakeMicPath, OnPcm, () => _stopped.TrySetResult());
            return;
        }
        _wave = new WaveInEvent
        {
            DeviceNumber = FindDevice(microphone),
            WaveFormat = new WaveFormat(SampleRate, 16, 1),
            BufferMilliseconds = 40,
            NumberOfBuffers = 4,
        };
        _wave.DataAvailable += OnData;
        _wave.RecordingStopped += (_, e) =>
        {
            _error = e.Exception;
            _stopped.TrySetResult();
        };
    }

    /// <summary>Fed with every buffer as it arrives (live text). Set it before <see cref="Start"/>.</summary>
    public LiveDictation? Live { get; set; }

    /// <summary>Loudness of the latest buffer, 0..1, for the level meter.</summary>
    public float Level { get; private set; }

    /// <summary>Loudest buffer so far: tells silence (a muted mic, a cough) from speech.</summary>
    public float MaxLevel { get; private set; }

    public TimeSpan Duration
    {
        get { lock (_lock) return TimeSpan.FromSeconds(_pcm.Length / (SampleRate * 2.0)); }
    }

    public void Start()
    {
        if (_fake is not null) _fake.Start();
        else _wave!.StartRecording();
    }

    void OnData(object? sender, WaveInEventArgs e) => OnPcm(e.Buffer.AsSpan(0, e.BytesRecorded));

    void OnPcm(ReadOnlySpan<byte> chunk)
    {
        lock (_lock) _pcm.Write(chunk);
        float peak = Wav.Peak(chunk);
        Level = peak;
        if (peak > MaxLevel) MaxLevel = peak;
        try { Live?.Feed(chunk); }
        catch (Exception e) { Log.Write($"Live text stopped taking audio: {e.Message}"); Live = null; }
    }

    /// <summary>Stops and returns the recording as a WAV file.</summary>
    public async Task<byte[]> StopAsync()
    {
        if (_fake is not null) _fake.Stop();
        else _wave!.StopRecording();
        await Task.WhenAny(_stopped.Task, Task.Delay(2000));
        if (_error is not null) throw new InvalidOperationException($"The microphone stopped: {_error.Message}");
        lock (_lock) return Wav.FromPcm16(_pcm.GetBuffer().AsSpan(0, (int)_pcm.Length), SampleRate, 1);
    }

    public void Dispose()
    {
        if (_wave is not null)
        {
            _wave.DataAvailable -= OnData;
            _wave.Dispose();
        }
        _fake?.Stop();
    }

    public static IReadOnlyList<string> Devices()
    {
        var names = new List<string>();
        for (int i = 0; i < WaveInEvent.DeviceCount; i++) names.Add(WaveInEvent.GetCapabilities(i).ProductName);
        return names;
    }

    /// <summary>The waveIn device number for a microphone name; -1 is the Windows default.</summary>
    public static int FindDevice(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return -1; // WAVE_MAPPER: the Windows default
        var devices = Devices();
        for (int i = 0; i < devices.Count; i++)
            if (string.Equals(devices[i], name, StringComparison.OrdinalIgnoreCase)) return i;
        // Windows cuts device names to 31 characters; match on the start.
        for (int i = 0; i < devices.Count; i++)
            if (name.StartsWith(devices[i], StringComparison.OrdinalIgnoreCase) || devices[i].StartsWith(name, StringComparison.OrdinalIgnoreCase)) return i;
        Log.Write($"Microphone \"{name}\" not found; using the default.");
        return -1;
    }

    /// <summary>
    /// A 16 kHz mono 16-bit WAV played in real time as if it were the microphone (40 ms buffers), then silence until
    /// the recording stops. Only for tests on machines with no audio device.
    /// </summary>
    sealed class FakeMic
    {
        readonly byte[] _audio;
        readonly OnPcmHandler _sink;
        readonly Action _stopped;
        volatile bool _stop;

        public FakeMic(string path, OnPcmHandler sink, Action stopped)
        {
            _audio = ReadPcm(path);
            _sink = sink;
            _stopped = stopped;
        }

        public void Start() => new Thread(Run) { IsBackground = true, Name = "shutupandtype fake mic" }.Start();

        public void Stop() => _stop = true;

        void Run()
        {
            const int chunk = SampleRate * 2 * 40 / 1000;
            var silence = new byte[chunk];
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (long sent = 0; !_stop; sent += chunk)
            {
                long wait = sent * 1000 / (SampleRate * 2) - clock.ElapsedMilliseconds;
                if (wait > 0) Thread.Sleep((int)wait);
                if (sent < _audio.Length) _sink(_audio.AsSpan((int)sent, (int)Math.Min(chunk, _audio.Length - sent)));
                else _sink(silence);
            }
            _stopped();
        }

        static byte[] ReadPcm(string path)
        {
            var wav = File.ReadAllBytes(path);
            for (int at = 12; at + 8 <= wav.Length;)
            {
                int size = BinaryPrimitives.ReadInt32LittleEndian(wav.AsSpan(at + 4));
                if (wav.AsSpan(at, 4).SequenceEqual("data"u8)) return wav.AsSpan(at + 8, Math.Min(size, wav.Length - at - 8)).ToArray();
                at += 8 + size + (size & 1);
            }
            throw new InvalidDataException($"{path} has no data chunk.");
        }
    }

    delegate void OnPcmHandler(ReadOnlySpan<byte> pcm);
}
