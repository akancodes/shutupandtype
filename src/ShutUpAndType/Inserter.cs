using ShutUpAndType.Core;

namespace ShutUpAndType;

/// <summary>Puts text where the user is typing: the focused window of whatever app is in front.</summary>
static class Inserter
{
    const ushort VK_BACK = 0x08, VK_RETURN = 0x0D, VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_INSERT = 0x2D, VK_V = 0x56;

    static readonly int[] HeldModifiers =
    {
        HotkeySpec.VkLControl, HotkeySpec.VkRControl, HotkeySpec.VkLShift, HotkeySpec.VkRShift,
        HotkeySpec.VkLMenu, HotkeySpec.VkRMenu, HotkeySpec.VkLWin, HotkeySpec.VkRWin,
    };

    public static async Task InsertAsync(string text, Settings s)
    {
        await HandsOffAsync();
        if (s.InsertMode == "type") Type(text);
        else await PasteAsync(text, s);
    }

    /// <summary>Ctrl+V pressed while Win is still down is Win+Ctrl+V; waits for the hands to come off the hotkey.</summary>
    static async Task HandsOffAsync()
    {
        for (int i = 0; i < 60 && HeldModifiers.Any(Native.IsPhysicallyDown); i++) await Task.Delay(25);
    }

    /// <summary>
    /// The text selected in the app in front, or null. Copies with Ctrl+Insert, not Ctrl+C: in a terminal with
    /// nothing selected Ctrl+C would interrupt the running program. The clipboard is given back afterwards.
    /// </summary>
    public static async Task<string?> CopySelectionAsync()
    {
        await HandsOffAsync();
        var saved = SavedClipboard.Take();
        try
        {
            Clipboard.Clear();
            Native.Send(Native.Key(VK_CONTROL, false), Native.Key(VK_INSERT, false), Native.Key(VK_INSERT, true), Native.Key(VK_CONTROL, true));
            for (int i = 0; i < 20; i++)
            {
                await Task.Delay(25);
                if (Clipboard.ContainsText()) return Clipboard.GetText();
            }
            return null;
        }
        catch (Exception e) when (e is System.Runtime.InteropServices.ExternalException or ThreadStateException)
        {
            Log.Write($"Copying the selection failed: {e.Message}");
            return null;
        }
        finally
        {
            try { saved?.Restore(); }
            catch (System.Runtime.InteropServices.ExternalException) { }
        }
    }

    /// <summary>"send": Enter after the text, once the app has taken the paste.</summary>
    public static async Task PressEnterAsync()
    {
        await HandsOffAsync();
        await Task.Delay(120);
        Native.Send(Native.Key(VK_RETURN, false), Native.Key(VK_RETURN, true));
    }

    /// <summary>"delete that" and undo: Backspace once per character of the last dictation.</summary>
    public static async Task DeleteBackAsync(int count)
    {
        await HandsOffAsync();
        var inputs = Enumerable.Range(0, count).SelectMany(_ => new[] { Native.Key(VK_BACK, false), Native.Key(VK_BACK, true) });
        foreach (var chunk in inputs.Chunk(200)) Native.Send(chunk);
    }

    static void Type(string text)
    {
        // A newline would be an Enter, which sends a half-finished prompt in a terminal.
        text = text.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ');
        var inputs = new List<Native.INPUT>(text.Length * 2);
        foreach (char c in text)
        {
            inputs.Add(Native.Unicode(c, up: false));
            inputs.Add(Native.Unicode(c, up: true));
        }
        // Large batches overflow some apps' input queues; send in slices.
        foreach (var chunk in inputs.Chunk(200)) Native.Send(chunk);
    }

    static async Task PasteAsync(string text, Settings s)
    {
        var saved = s.RestoreClipboard ? SavedClipboard.Take() : null;

        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, text);
        // Keep dictations out of Win+V history and away from clipboard sync.
        data.SetData("CanIncludeInClipboardHistory", new MemoryStream(BitConverter.GetBytes(0)));
        data.SetData("CanUploadToCloudClipboard", new MemoryStream(BitConverter.GetBytes(0)));
        Clipboard.SetDataObject(data, copy: true, retryTimes: 10, retryDelay: 50);

        Native.Send(s.PasteShortcut switch
        {
            "shift+insert" => new[]
            {
                Native.Key(VK_SHIFT, false), Native.Key(VK_INSERT, false), Native.Key(VK_INSERT, true), Native.Key(VK_SHIFT, true),
            },
            "ctrl+shift+v" => new[]
            {
                Native.Key(VK_CONTROL, false), Native.Key(VK_SHIFT, false), Native.Key(VK_V, false),
                Native.Key(VK_V, true), Native.Key(VK_SHIFT, true), Native.Key(VK_CONTROL, true),
            },
            _ => new[] { Native.Key(VK_CONTROL, false), Native.Key(VK_V, false), Native.Key(VK_V, true), Native.Key(VK_CONTROL, true) },
        });

        if (saved is null) return;
        // The target reads the clipboard when it handles the keystroke, which can lag in a busy terminal.
        await Task.Delay(800);
        try
        {
            if (Clipboard.ContainsText() && Clipboard.GetText() == text) saved.Restore();
        }
        catch (Exception e) when (e is System.Runtime.InteropServices.ExternalException or ThreadStateException)
        {
            Log.Write($"Clipboard restore skipped: {e.Message}");
        }
    }

    /// <summary>
    /// What was on the clipboard, in every format it was offered in (Excel's cells, a browser's formatted text and
    /// files all come back as they were), or nothing at all, so an empty clipboard is left empty. Put back with the
    /// flags that keep it out of Win+V history and clipboard sync a second time.
    /// </summary>
    sealed class SavedClipboard
    {
        readonly List<(string Format, object Data)> _items = new();

        public static SavedClipboard? Take()
        {
            var saved = new SavedClipboard();
            try
            {
                var data = Clipboard.GetDataObject();
                foreach (var format in data?.GetFormats(autoConvert: false) ?? Array.Empty<string>())
                {
                    // Formats Windows makes up from others, and a few that do not survive a copy, are left to be made again.
                    if (format is "CanIncludeInClipboardHistory" or "CanUploadToCloudClipboard" or "ExcludeClipboardContentFromMonitorProcessing") continue;
                    try
                    {
                        // Raw bytes, text, file lists and pictures copy back safely; anything else is left out.
                        if (data!.GetData(format, autoConvert: false) is { } value and (MemoryStream or string or string[] or Image))
                            saved._items.Add((format, value));
                    }
                    catch (Exception e) when (e is System.Runtime.InteropServices.ExternalException or OutOfMemoryException or ArgumentException or InvalidOperationException or NotSupportedException) { }
                }
                return saved;
            }
            catch (Exception e) when (e is System.Runtime.InteropServices.ExternalException or ThreadStateException)
            {
                Log.Write($"The clipboard could not be read ({e.Message}); it is not put back after this paste.");
                return null;
            }
        }

        public void Restore()
        {
            if (_items.Count == 0)
            {
                Clipboard.Clear();
                return;
            }
            var data = new DataObject();
            foreach (var (format, value) in _items)
            {
                try { data.SetData(format, value); }
                catch (Exception e) when (e is System.Runtime.InteropServices.ExternalException or ArgumentException) { }
            }
            data.SetData("CanIncludeInClipboardHistory", new MemoryStream(BitConverter.GetBytes(0)));
            data.SetData("CanUploadToCloudClipboard", new MemoryStream(BitConverter.GetBytes(0)));
            try { Clipboard.SetDataObject(data, copy: true, retryTimes: 10, retryDelay: 50); }
            catch (Exception e) when (e is System.Runtime.InteropServices.ExternalException or NotSupportedException)
            {
                // A format that would not go back: at least the text does.
                Log.Write($"The clipboard came back as text only: {e.Message}");
                if (_items.FirstOrDefault(i => i.Format == DataFormats.UnicodeText).Data is string text) Clipboard.SetText(text);
            }
        }
    }
}
