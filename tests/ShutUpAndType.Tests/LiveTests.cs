using System.Buffers.Binary;
using ShutUpAndType.Core;
using Xunit;

public class ChunkerTests
{
    const int Rate = Chunker.SampleRate;

    /// <summary>16 kHz mono PCM: speech-like tone where loud, near-silence (a faint hiss) otherwise.</summary>
    internal static byte[] Audio(params (double Seconds, bool Loud)[] parts)
    {
        var rng = new Random(7);
        var ms = new MemoryStream();
        var b = new byte[2];
        foreach (var (seconds, loud) in parts)
        {
            int n = (int)(seconds * Rate);
            for (int i = 0; i < n; i++)
            {
                double v = loud ? 0.3 * Math.Sin(2 * Math.PI * 220 * i / Rate) * (0.6 + 0.4 * Math.Sin(2 * Math.PI * 3 * i / Rate))
                                : (rng.NextDouble() - 0.5) * 0.004;
                BinaryPrimitives.WriteInt16LittleEndian(b, (short)(v * 32767));
                ms.Write(b);
            }
        }
        return ms.ToArray();
    }

    static List<Piece> Run(Chunker c, byte[] pcm, int step)
    {
        var pieces = new List<Piece>();
        for (int at = 0; at < pcm.Length; at += step) pieces.AddRange(c.Feed(pcm.AsSpan(at, Math.Min(step, pcm.Length - at))));
        if (c.Flush() is { } last) pieces.Add(last);
        return pieces;
    }

    [Theory]
    [InlineData(1280)]
    [InlineData(1001)]
    [InlineData(7)]
    public void Every_sample_lands_in_exactly_one_piece(int step)
    {
        var pcm = Audio((3, true), (0.8, false), (2.5, true), (0.7, false), (3, true), (1, false), (26, true), (0.3, false));
        var pieces = Run(new Chunker(), pcm, step);
        Assert.Equal(pcm, pieces.SelectMany(p => p.Pcm).ToArray());
        Assert.True(pieces.Count >= 3, $"{pieces.Count} pieces");
    }

    [Fact]
    public void Cuts_only_after_the_minimum_and_inside_a_pause()
    {
        var pcm = Audio((3, true), (0.8, false), (2.5, true), (0.8, false), (2, true));
        var pieces = Run(new Chunker(minSeconds: 4, pauseSeconds: 0.5), pcm, 1280);
        Assert.Equal(2, pieces.Count);
        // The first cut waits for the second pause: 3 + 0.8 + 2.5 = 6.3 s in, plus part of that pause.
        Assert.InRange(pieces[0].Seconds, 6.3, 7.1);
        Assert.All(pieces, p => Assert.True(p.HasSound));
    }

    [Fact]
    public void A_long_run_of_speech_is_cut_at_the_maximum()
    {
        var pcm = Audio((45, true));
        var pieces = Run(new Chunker(maxSeconds: 20), pcm, 1280);
        Assert.Equal(3, pieces.Count);
        Assert.All(pieces.Take(2), p => Assert.InRange(p.Seconds, 17.9, 20.01));
    }

    [Fact]
    public void A_short_dictation_is_one_piece_at_the_end()
    {
        var c = new Chunker();
        var pcm = Audio((0.4, false), (2, true), (0.6, false));
        Assert.Empty(c.Feed(pcm));
        var last = c.Flush();
        Assert.NotNull(last);
        Assert.Equal(pcm.Length, last!.Pcm.Length);
        Assert.Null(c.Flush());
    }

    [Fact]
    public void Silence_is_marked_so_it_is_never_sent()
    {
        var pieces = Run(new Chunker(minSeconds: 1), Audio((2, true), (3, false)), 1280);
        Assert.True(pieces[0].HasSound);
        Assert.False(pieces[^1].HasSound);
    }
}

public class LiveDictationTests
{
    static byte[] Speech(params double[] runs)
    {
        // runs of speech with 0.8 s pauses between them
        var parts = new List<(double, bool)>();
        foreach (var r in runs)
        {
            parts.Add((r, true));
            parts.Add((0.8, false));
        }
        return ChunkerTests.Audio(parts.ToArray());
    }

    [Fact]
    public async Task Pieces_go_out_in_order_each_with_the_text_before_it()
    {
        var befores = new List<string>();
        int n = 0;
        var live = new LiveDictation((wav, before, ct) =>
        {
            lock (befores) befores.Add(before);
            Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(wav, 0, 4));
            return Task.FromResult($"part{Interlocked.Increment(ref n)}");
        }, CancellationToken.None);
        var seen = new List<string>();
        live.TextChanged += t => { lock (seen) seen.Add(t); };

        var pcm = Speech(4.5, 4.5, 2);
        for (int at = 0; at < pcm.Length; at += 1280) live.Feed(pcm.AsSpan(at, Math.Min(1280, pcm.Length - at)));
        var text = await live.FinishAsync();

        Assert.Equal("part1 part2 part3", text);
        Assert.Equal(new[] { "", "part1", "part1 part2" }, befores);
        Assert.Equal(3, live.Sent);
        Assert.Equal("part1 part2 part3", live.Text);
        Assert.Contains("part1 part2", seen);
    }

    [Fact]
    public async Task One_failed_piece_fails_the_whole_so_the_recording_goes_in_one_go()
    {
        int n = 0;
        var live = new LiveDictation((_, _, _) =>
            ++n == 2 ? Task.FromException<string>(new ApiException("API error 500")) : Task.FromResult("ok"), CancellationToken.None);
        var pcm = Speech(4.5, 4.5, 2);
        live.Feed(pcm);
        await Assert.ThrowsAsync<ApiException>(live.FinishAsync);
    }

    [Fact]
    public async Task Silence_alone_sends_nothing()
    {
        int calls = 0;
        var live = new LiveDictation((_, _, _) => { calls++; return Task.FromResult("Thank you for watching."); }, CancellationToken.None);
        live.Feed(new byte[Chunker.SampleRate * 2 * 6]);
        Assert.Equal("", await live.FinishAsync());
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task Cancel_stops_what_is_in_flight()
    {
        var gate = new TaskCompletionSource<string>();
        var live = new LiveDictation(async (_, _, ct) =>
        {
            using (ct.Register(() => gate.TrySetCanceled(ct))) return await gate.Task;
        }, CancellationToken.None);
        live.Feed(Speech(4.5, 1));
        live.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(live.FinishAsync);
    }

    [Theory]
    [InlineData("", "hello", "hello")]
    [InlineData("hello", "", "hello")]
    [InlineData("hello ", " world", "hello world")]
    [InlineData("so", ", then", "so, then")]
    [InlineData("bitti", ".", "bitti.")]
    public void Join_puts_one_space_between_runs(string a, string b, string joined) =>
        Assert.Equal(joined, LiveDictation.Join(a, b));

    [Fact]
    public void Tail_starts_at_a_word()
    {
        var text = string.Join(" ", Enumerable.Range(1, 200).Select(i => $"word{i}"));
        var tail = LiveDictation.Tail(text, 50);
        Assert.True(tail.Length <= 50);
        Assert.StartsWith("word", tail);
        Assert.EndsWith("word200", tail);
        Assert.Equal("short text", LiveDictation.Tail(" short text "));
    }
}

public class UndoAndHoldTests
{
    [Theory]
    [InlineData("hello ", 6)]
    [InlineData("👍 ok", 4)]
    [InlineData("line\r\nnext", 9)]
    [InlineData("çğüşİ", 5)]
    public void Undo_counts_characters_the_way_an_editor_deletes_them(string text, int backspaces) =>
        Assert.Equal(backspaces, VoiceCommands.Backspaces(text));

    [Fact]
    public void The_undo_shortcut_needs_its_own_key()
    {
        var s = new Settings();
        s.Normalize();
        s.UndoHotkey = "f9";
        s.Validate();
        s.RepasteHotkey = "f9";
        Assert.Throws<FormatException>(s.Validate);
    }

    [Fact]
    public void IsHeld_needs_every_part_of_the_shortcut()
    {
        var spec = HotkeySpec.Parse("ctrl+win");
        Assert.True(spec.IsHeld(vk => vk is HotkeySpec.VkRControl or HotkeySpec.VkLWin));
        Assert.False(spec.IsHeld(vk => vk is HotkeySpec.VkRControl));
        Assert.False(spec.IsHeld(_ => false));
    }
}
