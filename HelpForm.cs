namespace CapsNumTray;

using System.Text;

/// <summary>
/// Resizable help window. Renders a structured, typographically styled view
/// of <see cref="s_helpText"/> via a <see cref="RichTextBox"/>.
///
/// Formatting mirrors MicMute's HelpWindow: title → large bold, section
/// headers (lines starting with ——— or ---) → semibold blue, body → regular.
/// </summary>
internal sealed class HelpForm : Form
{
    private readonly RichTextBox _textBox;

    // Fonts + colors inlined — CapsNumTray has no UiTokens class. Same values
    // as MicMute/UiTokens so the two help windows read identically.
    private const string PrimaryFont  = "Segoe UI";
    private const string SemiboldFont = "Segoe UI Semibold";
    private const float  TitleSize    = 13.5f;
    private const float  HeaderSize   = 10.75f;
    private const float  BodySize     = 9.75f;

    // Dark-theme text colors pulled from Theme.cs — section headers use the
    // Catppuccin Blue accent for visual hierarchy against the body.
    private static readonly Color s_titleColor  = Theme.FgColor;
    private static readonly Color s_headerColor = Theme.AccentBlue;
    private static readonly Color s_bodyColor   = Theme.FgColor;

    // Static fonts live for process lifetime — no per-instance Dispose needed.
    private static readonly Font s_titleFont  = new(PrimaryFont, TitleSize, FontStyle.Bold);
    private static readonly Font s_headerFont = new(SemiboldFont, HeaderSize, FontStyle.Bold);
    private static readonly Font s_bodyFont   = new(PrimaryFont, BodySize);

    private static readonly string s_helpText = @"CAPSNUMTRAY — Caps/Num/Scroll Lock Tray Indicators

CapsNumTray adds independent system tray icons that show the current state of your Caps Lock, Num Lock, and Scroll Lock keys. Left-click to toggle, right-click for options.

Bright icon = key is ON
Dim icon = key is OFF

——— BASIC USAGE ———————————————————

• Left-click any tray icon to toggle that key.
• Right-click any icon for a menu with toggle, visibility, settings, and exit.

——— SETTINGS —————————————————————

Show Caps/Num/Scroll Lock icon: Choose which icons appear in the tray. Scroll Lock is hidden by default. At least one must remain visible.

Active icon color: The color of an icon while its key is ON. Green (default), Monochrome (white on a dark taskbar, dark gray on a light one), Windows accent (follows your Windows accent color, in a shade that stays readable on the taskbar), or Custom to pick your own. If Windows shows the accent color on the taskbar itself, Windows accent uses monochrome so the icons stay visible.

Show OSD tooltip on toggle: A small floating tooltip appears briefly showing the new state after toggling.

Beep on toggle: Plays a short tone when you press a lock key or toggle it from the tray. Higher pitch = ON, lower pitch = OFF. Volume sets how loud it is.

Run at Windows startup: Creates a shortcut in your Startup folder so CapsNumTray launches automatically at login.

All settings are saved to CapsNumTray.ini and persist across restarts.

——— TRAY ICONS ———————————————————

Icons are embedded in the application. When running from source, icons are loaded from the icons/ folder. Light-theme OFF variants are used automatically when Windows is set to a light taskbar theme. If all else fails, Windows built-in system icons are used as a fallback.

——— TECHNICAL NOTES ——————————————

CapsNumTray uses the Win32 Shell_NotifyIconW API directly to support multiple independent tray icons. A low-level keyboard hook detects toggle key changes instantly. A lightweight backup check (every second by default, adjustable in Settings) catches external changes (RDP, other apps) and keeps the tray in sync if the keyboard hook ever stops working. Icons are automatically re-added if Explorer restarts, and tray state resyncs on resume from sleep and on RDP reconnect.

Backup check interval: Controls how often the app checks key states independently of the keyboard hook. Range: 0 (automatic, every second, the default) to 300 seconds (5 minutes). The keyboard hook handles normal key presses instantly; this is the safety net for anything the hook misses.";

    public HelpForm()
    {
        // Match SettingsForm's first-show optimizations so opening Help from
        // the dark Settings dialog doesn't visibly flicker through a system-
        // default light frame.
        SetStyle(
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint,
            true);

        // Hold layout until every control is added (ResumeLayout below). Otherwise setting
        // AutoScaleMode scales the still-empty form at once, and the controls added afterwards
        // keep their 96-DPI sizes, padding and margins inside a 150% window.
        SuspendLayout();
        Text = "CapsNumTray v" + TrayApplication.Version + " — Help";
        TopMost = true;
        BackColor = Theme.BgColor;
        ForeColor = Theme.FgColor;
        ShowInTaskbar = false;
        // Wide enough to keep the title on one line at every scale, clear of the scrollbar.
        ClientSize = new Size(570, 560);
        MinimumSize = new Size(440, 360);
        StartPosition = FormStartPosition.CenterScreen;
        // Pin design baseline to 96 DPI BEFORE setting AutoScaleMode so the
        // ClientSize/MinimumSize literals above scale uniformly from 96 DPI
        // regardless of which monitor first realizes this form. Without the
        // pin, AutoScaleDimensions defaults to whatever first monitor reports
        // and a 125%/150% laptop double-scales the form on first show.
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;

        const int margin = 18;
        const int topGap = 14;

        _textBox = new RichTextBox
        {
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.BgColor,
            ForeColor = Theme.FgColor,
            ScrollBars = RichTextBoxScrollBars.Vertical,
            DetectUrls = false,
            WordWrap = true,
            TabStop = false,
            Location = new Point(margin, topGap),
            Size = new Size(ClientSize.Width - 2 * margin, ClientSize.Height - topGap - margin),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
        };
        Controls.Add(_textBox);

        ResumeLayout(false);
        PerformLayout();

        RenderHelp();

        // Kill the default "all text selected on show" behaviour.
        Shown += (_, _) =>
        {
            _textBox.SelectionStart = 0;
            _textBox.SelectionLength = 0;
            _textBox.DeselectAll();
            ActiveControl = null;
        };
    }

    private void RenderHelp()
    {
        _textBox.Clear();

        var body = new StringBuilder();

        void FlushBody()
        {
            if (body.Length == 0) return;
            // Collapse leading blank lines so sections don't have stacked gaps.
            var text = body.ToString().TrimStart('\r', '\n');
            body.Clear();
            if (text.Length == 0) return;
            _textBox.SelectionFont = s_bodyFont;
            _textBox.SelectionColor = s_bodyColor;
            _textBox.AppendText(text);
        }

        var lines = s_helpText.Replace("\r\n", "\n").Split('\n');
        bool titleWritten = false;

        foreach (var raw in lines)
        {
            if (!titleWritten)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                _textBox.SelectionFont = s_titleFont;
                _textBox.SelectionColor = s_titleColor;
                _textBox.AppendText(raw.Trim() + "\n\n");
                titleWritten = true;
                continue;
            }

            if (raw.StartsWith("———") || raw.StartsWith("---"))
            {
                FlushBody();
                var title = raw.Trim().Trim('—', '-', ' ');
                if (title.Length == 0) continue;
                _textBox.AppendText("\n");
                _textBox.SelectionFont = s_headerFont;
                _textBox.SelectionColor = s_headerColor;
                _textBox.AppendText(title + "\n\n");
                continue;
            }

            body.AppendLine(raw);
        }
        FlushBody();

        _textBox.SelectionStart = 0;
        _textBox.SelectionLength = 0;
    }

    // Static fonts live for process lifetime; base.Dispose handles the RichTextBox.
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Match titlebar to the active chrome theme — same dual-attribute
        // pattern as SettingsForm. dark=1 = dark titlebar, dark=0 = light.
        // Try the modern attr 20 first; only fall back to legacy attr 19 on
        // Win10 1809–19H2 if attr 20 fails.
        int dark = Theme.IsDark ? 1 : 0;
        int hr = NativeMethods.DwmSetWindowAttribute(
            Handle, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE,
            ref dark, sizeof(int));
        if (hr != 0)
        {
            NativeMethods.DwmSetWindowAttribute(
                Handle, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1,
                ref dark, sizeof(int));
        }
    }
}
