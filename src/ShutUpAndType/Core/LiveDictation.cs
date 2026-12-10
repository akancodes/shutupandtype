namespace ShutUpAndType.Core;

/// <summary>
/// Live text: the dictation is transcribed piece by piece while the speaker talks (<see cref="Chunker"/> cuts it at
/// the pauses), each piece with the text before it as context, one at a time and in order. When they let go only
/// the last piece is left, and the words so far can be shown as they come.
///
/// Silent pieces are not sent (a speech model makes words up from silence). If any piece fails, the whole chain
/// fails and <see cref="FinishAsync"/> throws: the caller then transcribes the whole recording in one go.
/// Feed is called from the audio thread; everything else may be called from any thread.
/// </summary>
public sealed class LiveDictation
{
    /// <summary>(wav, the text so far, cancellation) → the piece's words.</summary>
    public delegate Task<string> TranscribePiece(byte[] wav, string before, CancellationToken ct);

    readonly TranscribePiece _transcribe;
    readonly Chunker _chunker;
    readonly CancellationTokenSource _cts;
    readonly object _gate = new();
    Task<string> _chain = Task.FromResult("");
    bool _finished;
    string _text = "";

    public LiveDictation(TranscribePiece transcribe, CancellationToken ct, Chunker? chunker = null)
    {
        _transcribe = transcribe;
        _chunker = chunker ?? new Chunker();
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
    }

    /// <summary>The words so far, each time a piece comes back (raised on a pool thread).</summary>
    public event Action<string>? TextChanged;

    public string Text { get { lock (_gate) return _text; } }

    /// <summary>Pieces sent so far.</summary>
    public int Sent { get; private set; }

    public void Feed(ReadOnlySpan<byte> pcm)
    {
        lock (_gate)
        {
            if (_finished) return;
            foreach (var piece in _chunker.Feed(pcm)) Queue(piece);
        }
    }

    /// <summary>The last piece goes out; returns the whole text once every piece is back. Throws if any piece failed.</summary>
    public Task<string> FinishAsync()
    {
        lock (_gate)
        {
            if (!_finished)
            {
                _finished = true;
                if (_chunker.Flush() is { } last) Queue(last);
            }
            return _chain;
        }
    }

    /// <summary>The dictation was thrown away: what is in flight stops, and its failure is not reported anywhere.</summary>
    public void Cancel()
    {
        lock (_gate) _finished = true;
        _cts.Cancel();
        _ = _chain.ContinueWith(t => _ = t.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
    }

    void Queue(Piece piece)
    {
        if (!piece.HasSound) return;
        Sent++;
        _chain = Next(_chain, piece);
    }

    async Task<string> Next(Task<string> previous, Piece piece)
    {
        var before = await previous.ConfigureAwait(false);
        var wav = Wav.FromPcm16(piece.Pcm, Chunker.SampleRate, 1);
        var heard = await _transcribe(wav, before, _cts.Token).ConfigureAwait(false);
        var text = Join(before, heard);
        lock (_gate) _text = text;
        TextChanged?.Invoke(text);
        return text;
    }

    /// <summary>Two runs of words as one text: a space between them, none before punctuation that closes.</summary>
    public static string Join(string before, string next)
    {
        before = before.TrimEnd();
        next = next.Trim();
        if (before.Length == 0) return next;
        if (next.Length == 0) return before;
        return ".,;:!?)…".Contains(next[0]) ? before + next : before + " " + next;
    }

    /// <summary>The end of the text so far, from a word boundary: context for the next piece, short enough to stay cheap.</summary>
    public static string Tail(string text, int max = 220)
    {
        text = text.Trim();
        if (text.Length <= max) return text;
        var tail = text[^max..];
        int space = tail.IndexOf(' ');
        return space >= 0 && space < tail.Length - 1 ? tail[(space + 1)..] : tail;
    }
}
