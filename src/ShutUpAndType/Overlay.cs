using System.Drawing.Drawing2D;
using Microsoft.Win32;
using ShutUpAndType.Look;

namespace ShutUpAndType;

enum OverlayMode { Hidden, Listening, HandsFree, Working, Done, Message }

/// <summary>
/// The small pill at the bottom of the screen. It never takes focus and lets clicks through,
/// so the text still lands in the window the user is typing in.
/// The theme's palette for the system's app theme (light or dark, read each time it shows); the state hues are the
/// window page's (index.html, --live/--free/--work/--ok/--warn), softened to sit on the warm greys.
/// </summary>
sealed class Overlay : Form
{
    ThemePalette P = ThemeColors.Dark;
    Color Live, Free, Work, Ok, Warn;
    bool? _dark;

    const int BaseWidth = 260, LiveWidth = 560, BaseHeight = 44;
    const int Bars = 18;

    readonly System.Windows.Forms.Timer _tick = new() { Interval = 33 };
    readonly float[] _levels = new float[Bars];
    Func<float>? _level;
    OverlayMode _mode = OverlayMode.Hidden;
    string _text = "";
    string _hint = "";
    string _live = "";
    DateTime _since;
    DateTime _hideAt = DateTime.MaxValue;
    Font? _font, _small;

    public Overlay()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        ApplyTheme();
        DoubleBuffered = true;
        // Layered (WinForms sets that up for an opacity under 1) and transparent to the mouse: a click on the pill
        // goes to the app under it, the chat box or Send button that is often right there.
        Opacity = 0.97;
        _tick.Tick += (_, _) => OnTick();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            const int WS_EX_TOPMOST = 0x8, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOPMOST | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_NCHITTEST = 0x84, WM_MOUSEACTIVATE = 0x21, HTTRANSPARENT = -1, MA_NOACTIVATE = 3;
        if (m.Msg == WM_NCHITTEST) { m.Result = HTTRANSPARENT; return; }
        if (m.Msg == WM_MOUSEACTIVATE) { m.Result = MA_NOACTIVATE; return; }
        base.WndProc(ref m);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int round = 2; // DWMWCP_ROUND: Windows 11 rounds the corners
        Native.DwmSetWindowAttribute(Handle, 33, ref round, sizeof(int));
        SetBorder();
    }

    void SetBorder()
    {
        int border = P.Ink.R | P.Ink.G << 8 | P.Ink.B << 16; // DWMWA_BORDER_COLOR (COLORREF): an ink edge on Windows 11
        Native.DwmSetWindowAttribute(Handle, 34, ref border, sizeof(int));
    }

    static bool SystemDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int light && light == 0;
        }
        catch (Exception e) when (e is System.Security.SecurityException or IOException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>Picks the light or dark set when the system's app theme changed since the pill last showed.</summary>
    void ApplyTheme()
    {
        bool dark = SystemDark();
        if (_dark == dark) return;
        _dark = dark;
        P = ThemeColors.For(dark);
        // Monochrome: every state is ink; the words and the dot's motion tell them apart.
        (Live, Free, Work, Ok, Warn) = (P.Ink, P.Ink, P.Ink, P.Ink, P.Ink);
        BackColor = P.Screen;
        if (IsHandleCreated) SetBorder();
    }

    public void ShowListening(Func<float> level, string title = "Listening", string hint = "Release to send · Space: hands-free · Esc")
    {
        _level = level;
        Array.Clear(_levels);
        _live = "";
        Set(OverlayMode.Listening, title, hint, TimeSpan.Zero);
    }

    /// <summary>Live text: the words heard so far replace the hint line, newest at the right, and the pill widens.</summary>
    public void SetLive(string text)
    {
        if (_mode is not (OverlayMode.Listening or OverlayMode.HandsFree or OverlayMode.Working)) return;
        bool grow = _live.Length == 0 && text.Length > 0;
        _live = text.Trim();
        if (grow && Visible) Place();
        Invalidate();
    }

    public void ShowHandsFree(string sendHint = "Hotkey to send") => Set(OverlayMode.HandsFree, "Listening hands-free", sendHint + " · Esc to cancel", TimeSpan.Zero);

    public void ShowWorking(string title = "Transcribing")
    {
        _level = null;
        Set(OverlayMode.Working, title, "Esc to cancel", TimeSpan.Zero);
    }

    public void ShowDone(string text)
    {
        _level = null;
        _live = "";
        Set(OverlayMode.Done, text, "", TimeSpan.FromMilliseconds(900));
    }

    public void ShowMessage(string text, string hint = "", double seconds = 4)
    {
        _level = null;
        _live = "";
        Set(OverlayMode.Message, text, hint, TimeSpan.FromSeconds(seconds));
    }

    public void HideNow()
    {
        _mode = OverlayMode.Hidden;
        _level = null;
        _live = "";
        _tick.Stop();
        Hide();
    }

    public OverlayMode Mode => _mode;

    void Set(OverlayMode mode, string text, string hint, TimeSpan autoHide)
    {
        bool wasHidden = _mode == OverlayMode.Hidden || !Visible;
        if (wasHidden) ApplyTheme();
        bool resize = Visible && Width != WidthFor(_live);
        _mode = mode;
        _text = text;
        _hint = hint;
        _since = DateTime.Now;
        _hideAt = autoHide == TimeSpan.Zero ? DateTime.MaxValue : DateTime.Now + autoHide;
        if (wasHidden || resize) Place();
        if (!Visible) Show();
        _tick.Start();
        Invalidate();
    }

    void Place()
    {
        var fg = Native.GetForegroundWindow();
        var screen = fg != IntPtr.Zero ? Screen.FromHandle(fg) : Screen.FromPoint(Cursor.Position);
        float scale = DeviceDpi / 96f;
        var size = new Size(WidthFor(_live), (int)(BaseHeight * scale));
        var area = screen.WorkingArea;
        Bounds = new Rectangle(area.Left + (area.Width - size.Width) / 2, area.Bottom - size.Height - (int)(28 * scale), size.Width, size.Height);
    }

    int WidthFor(string live) => (int)((live.Length > 0 ? LiveWidth : BaseWidth) * (DeviceDpi / 96f));

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        _font?.Dispose();
        _small?.Dispose();
        _font = _small = null;
    }

    void OnTick()
    {
        if (DateTime.Now >= _hideAt)
        {
            HideNow();
            return;
        }
        if (_level is not null)
        {
            Array.Copy(_levels, 1, _levels, 0, Bars - 1);
            // Speech peaks sit far below full scale; a square root makes quiet talk visible.
            _levels[Bars - 1] = MathF.Min(1, MathF.Sqrt(_level()) * 1.4f);
        }
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        float s = DeviceDpi / 96f;
        // Sizes in pixels times the window's own DPI scale, so the pill looks the same on every monitor.
        _font ??= new Font("Segoe UI Semibold", 13f * s, GraphicsUnit.Pixel);
        _small ??= new Font("Segoe UI", 11f * s, GraphicsUnit.Pixel);
        var font = _font;
        var small = _small;

        float t = (float)(DateTime.Now - _since).TotalSeconds;
        float pad = 14 * s, mid = Height / 2f;

        var accent = _mode switch
        {
            OverlayMode.Listening => Live,
            OverlayMode.HandsFree => Free,
            OverlayMode.Working => Work,
            OverlayMode.Done => Ok,
            _ => Warn,
        };

        // Status dot: pulses while listening, spins while working.
        float dot = 9 * s;
        if (_mode == OverlayMode.Working)
        {
            using var pen = new Pen(accent, 2.2f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(pen, pad, mid - dot / 2 - 1 * s, dot + 2 * s, dot + 2 * s, t * 360 % 360, 270);
        }
        else
        {
            float pulse = _mode is OverlayMode.Listening or OverlayMode.HandsFree ? 0.75f + 0.25f * MathF.Sin(t * 6) : 1;
            using var brush = new SolidBrush(Color.FromArgb((int)(255 * pulse), accent));
            g.FillEllipse(brush, pad, mid - dot / 2, dot, dot);
        }

        float textX = pad + dot + 10 * s;
        float right = Width - pad;
        if (_level is not null && _mode is OverlayMode.Listening or OverlayMode.HandsFree)
        {
            // Level meter on the right.
            float barW = 3 * s, gap = 2 * s;
            float meterW = Bars * (barW + gap);
            float x0 = Width - pad - meterW;
            using var bar = new SolidBrush(Color.FromArgb(220, P.Ink));
            for (int i = 0; i < Bars; i++)
            {
                float h = MathF.Max(2 * s, _levels[i] * (Height - 18 * s));
                g.FillRectangle(bar, x0 + i * (barW + gap), mid - h / 2, barW, h);
            }
            right = x0 - 8 * s;
        }

        using var white = new SolidBrush(P.Ink);
        using var grey = new SolidBrush(P.Ink2);
        using var fmt = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        string title = _mode == OverlayMode.Working ? _text + new string('.', 1 + (int)(t * 3) % 3) : _text;
        if (_live.Length > 0)
        {
            g.DrawString(title, small, grey, new RectangleF(textX, mid - 16 * s, right - textX, 15 * s), fmt);
            g.DrawString(Tail(g, _live, font, right - textX - 4 * s), font, white, new RectangleF(textX, mid - 1 * s, right - textX, 19 * s), fmt);
        }
        else if (_hint.Length > 0)
        {
            g.DrawString(title, font, white, new RectangleF(textX, mid - 16 * s, right - textX, 18 * s), fmt);
            g.DrawString(_hint, small, grey, new RectangleF(textX, mid + 1 * s, right - textX, 15 * s), fmt);
        }
        else
        {
            g.DrawString(title, font, white, new RectangleF(textX, mid - 9 * s, right - textX, 19 * s), fmt);
        }
    }

    /// <summary>The end of the text that fits the width, with "…" in front when the start had to go.</summary>
    static string Tail(Graphics g, string text, Font font, float width)
    {
        text = text.ReplaceLineEndings(" ");
        if (g.MeasureString(text, font).Width <= width) return text;
        int lo = 0, hi = text.Length;
        while (lo < hi)
        {
            int mid = (lo + hi) / 2;
            if (g.MeasureString("…" + text[mid..], font).Width <= width) hi = mid;
            else lo = mid + 1;
        }
        int space = text.IndexOf(' ', lo);
        return "…" + (space >= 0 && space < text.Length - 1 ? text[(space + 1)..] : text[lo..]);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tick.Dispose();
            _font?.Dispose();
            _small?.Dispose();
        }
        base.Dispose(disposing);
    }
}
