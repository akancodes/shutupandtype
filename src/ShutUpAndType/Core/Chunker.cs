using System.Buffers.Binary;

namespace ShutUpAndType.Core;

/// <summary>A run of a dictation: its 16 kHz mono 16-bit audio, and whether anything in it is louder than silence.</summary>
public sealed record Piece(byte[] Pcm, bool HasSound)
{
    public double Seconds => Pcm.Length / (Chunker.SampleRate * 2.0);
}

/// <summary>
/// Cuts a live dictation into pieces at the speaker's pauses, so each piece can be transcribed while they are still
/// talking and only the last one is left to wait for when they let go.
///
/// Unlike the meeting <see cref="Segmenter"/> it never drops audio: every sample lands in exactly one piece, so a
/// quiet word cannot go missing. A piece is cut only once it is <c>minSeconds</c> long, in the middle of a pause of
/// at least <c>pauseSeconds</c>; one that runs past <c>maxSeconds</c> is cut at the quietest 100 ms of its last two
/// seconds. A frame is quiet when it is far below the loudest speech heard so far, so a fan or a hiss stays quiet.
/// </summary>
public sealed class Chunker
{
    public const int SampleRate = 16000;
    const int FrameBytes = 640; // 20 ms
    const double FrameSeconds = 0.02;
    /// <summary>The loudness that tells a recording with sound from a muted mic (the same line the recorder uses).</summary>
    public const float SoundPeak = 0.015f;

    readonly int _minFrames, _pauseFrames, _maxFrames;
    readonly List<byte[]> _frames = new();
    readonly List<float> _rms = new();
    readonly byte[] _carry = new byte[FrameBytes];
    int _carried;
    int _quietRun;
    float _loudest;

    public Chunker(double minSeconds = 4, double pauseSeconds = 0.5, double maxSeconds = 20)
    {
        _minFrames = (int)(minSeconds / FrameSeconds);
        _pauseFrames = Math.Max(2, (int)(pauseSeconds / FrameSeconds));
        _maxFrames = Math.Max(_minFrames + 1, (int)(maxSeconds / FrameSeconds));
    }

    /// <summary>The pieces this audio completed (usually none).</summary>
    public IReadOnlyList<Piece> Feed(ReadOnlySpan<byte> pcm)
    {
        var done = new List<Piece>();
        while (pcm.Length > 0)
        {
            int take = Math.Min(FrameBytes - _carried, pcm.Length);
            pcm[..take].CopyTo(_carry.AsSpan(_carried));
            _carried += take;
            pcm = pcm[take..];
            if (_carried < FrameBytes) break;
            _carried = 0;
            Frame(_carry.ToArray(), done);
        }
        return done;
    }

    /// <summary>The end of the dictation: whatever is left, as the last piece (null when nothing is).</summary>
    public Piece? Flush()
    {
        var rest = Take(_frames.Count);
        if (_carried > 0)
        {
            var tail = new byte[rest.Pcm.Length + _carried];
            rest.Pcm.CopyTo(tail, 0);
            _carry.AsSpan(0, _carried).CopyTo(tail.AsSpan(rest.Pcm.Length));
            bool sound = rest.HasSound || Wav.Peak(_carry.AsSpan(0, _carried)) >= SoundPeak;
            _carried = 0;
            rest = new Piece(tail, sound);
        }
        return rest.Pcm.Length == 0 ? null : rest;
    }

    void Frame(byte[] frame, List<Piece> done)
    {
        float rms = Rms(frame);
        _loudest = Math.Max(_loudest, rms);
        _frames.Add(frame);
        _rms.Add(rms);

        // Quiet: well under the loudest speech so far. Before any speech, everything is quiet.
        bool quiet = rms < Math.Max(0.0035f, Math.Min(0.02f, _loudest * 0.12f));
        _quietRun = quiet ? _quietRun + 1 : 0;

        if (_frames.Count >= _minFrames && _quietRun >= _pauseFrames)
        {
            // In the middle of the pause: both pieces keep a little silence around their words.
            done.Add(Take(_frames.Count - _quietRun / 2));
            _quietRun = _frames.Count; // what is left is the second half of the pause
        }
        else if (_frames.Count >= _maxFrames)
        {
            int from = Math.Max(0, _frames.Count - 100), cut = _frames.Count;
            float best = float.MaxValue;
            for (int i = from; i + 5 <= _frames.Count; i++)
            {
                float sum = 0;
                for (int j = i; j < i + 5; j++) sum += _rms[j];
                if (sum < best)
                {
                    best = sum;
                    cut = i + 2;
                }
            }
            done.Add(Take(Math.Max(1, cut)));
            _quietRun = 0;
        }
    }

    /// <summary>The first <paramref name="count"/> frames as a piece; the rest stay for the next one.</summary>
    Piece Take(int count)
    {
        count = Math.Clamp(count, 0, _frames.Count);
        var pcm = new byte[count * FrameBytes];
        bool sound = false;
        for (int i = 0; i < count; i++)
        {
            _frames[i].CopyTo(pcm, i * FrameBytes);
            if (!sound && Wav.Peak(_frames[i]) >= SoundPeak) sound = true;
        }
        _frames.RemoveRange(0, count);
        _rms.RemoveRange(0, count);
        return new Piece(pcm, sound);
    }

    static float Rms(ReadOnlySpan<byte> frame)
    {
        double sum = 0;
        for (int i = 0; i + 1 < frame.Length; i += 2)
        {
            double v = BinaryPrimitives.ReadInt16LittleEndian(frame[i..]) / 32768.0;
            sum += v * v;
        }
        return (float)Math.Sqrt(sum / (frame.Length / 2));
    }
}
