using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BetterJoyForCemu {
    // Light/dark colour palette for the WinForms interface.
    // The "auto" mode follows the Windows "app mode" setting.
    public sealed class UiTheme {
        public const string AutoMode = "auto";
        public const string LightMode = "light";
        public const string DarkMode = "dark";

        public static UiTheme Current = Create(false, AutoMode, false);

        // The configured mode (auto, light or dark) and what it resolved to.
        public string Mode { get; private set; }
        public bool IsDark { get; private set; }
        public bool SystemDark { get; private set; }

        public Color Window, Text, Muted, Surface, StatusOk, Button, ButtonText, Border, Link, Badge, UpdateReady;
        public Color Input, InputText, Console, ConsoleText;
        public Color BatteryMid, BatteryLow, BatteryCritical;

        private UiTheme() { }

        private static UiTheme Create(bool dark, string mode, bool systemDark) {
            var theme = new UiTheme { Mode = mode, IsDark = dark, SystemDark = systemDark };
            if (dark) {
                theme.Window = Color.FromArgb(17, 22, 30);
                theme.Text = Color.FromArgb(226, 232, 240);
                theme.Muted = Color.FromArgb(140, 155, 176);
                theme.Surface = Color.FromArgb(28, 35, 46);
                theme.StatusOk = Color.FromArgb(26, 60, 52);
                theme.Button = Color.FromArgb(46, 57, 75);
                theme.ButtonText = Color.FromArgb(205, 222, 242);
                theme.Border = Color.FromArgb(52, 64, 84);
                theme.Link = Color.FromArgb(122, 178, 240);
                theme.Badge = Color.FromArgb(40, 52, 70);
                theme.UpdateReady = Color.FromArgb(122, 92, 28);
                theme.Input = Color.FromArgb(36, 44, 58);
                theme.InputText = Color.FromArgb(226, 232, 240);
                theme.Console = Color.FromArgb(10, 14, 20);
                theme.ConsoleText = Color.FromArgb(206, 224, 237);
                theme.BatteryMid = Color.FromArgb(62, 64, 36);
                theme.BatteryLow = Color.FromArgb(86, 60, 30);
                theme.BatteryCritical = Color.FromArgb(92, 42, 42);
            } else {
                theme.Window = Color.FromArgb(242, 245, 249);
                theme.Text = Color.FromArgb(27, 38, 57);
                theme.Muted = Color.FromArgb(89, 105, 128);
                theme.Surface = Color.White;
                theme.StatusOk = Color.FromArgb(224, 241, 237);
                theme.Button = Color.FromArgb(227, 234, 243);
                theme.ButtonText = Color.FromArgb(29, 58, 92);
                theme.Border = Color.FromArgb(220, 227, 236);
                theme.Link = Color.FromArgb(29, 80, 145);
                theme.Badge = Color.FromArgb(234, 240, 247);
                theme.UpdateReady = Color.FromArgb(255, 222, 157);
                theme.Input = SystemColors.Window;
                theme.InputText = SystemColors.WindowText;
                theme.Console = Color.FromArgb(24, 34, 49);
                theme.ConsoleText = Color.FromArgb(206, 224, 237);
                theme.BatteryMid = Color.FromArgb(237, 241, 218);
                theme.BatteryLow = Color.FromArgb(255, 232, 204);
                theme.BatteryCritical = Color.FromArgb(253, 219, 217);
            }
            return theme;
        }

        // Labels for the Theme button. They live here, not in UiTextCatalog, so the theme does not
        // depend on how the interface text is stored; every Chinese language code gets Chinese.
        public static string ButtonLabel(string mode, string languageCode) {
            bool chinese = languageCode != null && languageCode.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
            mode = NormalizeMode(mode);
            string name = chinese
                ? (mode == DarkMode ? "深色" : mode == LightMode ? "浅色" : "自动")
                : (mode == DarkMode ? "Dark" : mode == LightMode ? "Light" : "Auto");
            return (chinese ? "主题：" : "Theme: ") + name;
        }

        // Anything other than "light" or "dark" (including empty or unknown values) means auto.
        public static string NormalizeMode(string code) {
            if (code != null) {
                code = code.Trim().ToLowerInvariant();
                if (code == LightMode || code == DarkMode) return code;
            }
            return AutoMode;
        }

        public static UiTheme ForCode(string code) {
            return ForCode(code, null);
        }

        // systemDark overrides the Windows setting (used by tests).
        public static UiTheme ForCode(string code, bool? systemDark) {
            string mode = NormalizeMode(code);
            bool system = mode == AutoMode ? (systemDark ?? DetectSystemDark()) : (systemDark ?? false);
            bool dark = mode == DarkMode || (mode == AutoMode && system);
            return Create(dark, mode, system);
        }

        // auto -> light -> dark -> auto
        public UiTheme Next() {
            string next = Mode == AutoMode ? LightMode : Mode == LightMode ? DarkMode : AutoMode;
            return ForCode(next, SystemDark);
        }

        // Re-resolves an automatic theme against the current Windows setting.
        public UiTheme Refresh() {
            return ForCode(Mode);
        }

        public static Color Mix(Color from, Color to, float amount) {
            if (amount <= 0f) return from;
            if (amount >= 1f) return to;
            return Color.FromArgb(
                (int)Math.Round(from.A + (to.A - from.A) * amount),
                (int)Math.Round(from.R + (to.R - from.R) * amount),
                (int)Math.Round(from.G + (to.G - from.G) * amount),
                (int)Math.Round(from.B + (to.B - from.B) * amount));
        }

        // A palette part-way between two themes; it reports the target's mode and darkness.
        public static UiTheme Blend(UiTheme from, UiTheme to, float amount) {
            var blended = new UiTheme { Mode = to.Mode, IsDark = to.IsDark, SystemDark = to.SystemDark };
            foreach (FieldInfo field in typeof(UiTheme).GetFields(BindingFlags.Public | BindingFlags.Instance)) {
                if (field.FieldType != typeof(Color)) continue;
                field.SetValue(blended, Mix((Color)field.GetValue(from), (Color)field.GetValue(to), amount));
            }
            return blended;
        }

        public static bool DetectSystemDark() {
            try {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) {
                    object value = key == null ? null : key.GetValue("AppsUseLightTheme");
                    if (value is int) return (int)value == 0;
                }
            } catch (Exception) { }
            return false;
        }

        public Color Battery(int level) {
            switch (level) {
                case 4:
                case 3: return StatusOk;
                case 2: return BatteryMid;
                case 1: return BatteryLow;
                default: return BatteryCritical;
            }
        }

        public void StyleButton(Button button) {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = Button;
            button.ForeColor = ButtonText;
            ButtonSkin.Attach(button);
        }

        // Colours every control below the root that does not simply inherit them from its parent.
        // colorsOnly skips the one-off structural work, so it is cheap enough to run on every
        // frame of a theme transition.
        public void Apply(Control root, bool colorsOnly) {
            foreach (Control child in root.Controls) {
                Style(child, colorsOnly);
                Apply(child, colorsOnly);
            }
        }

        public void Apply(Control root) {
            Apply(root, false);
        }

        // Themes a secondary dialog. The light theme leaves the stock dialogs untouched.
        public void ApplyToDialog(Form form) {
            if (!IsDark) return;
            form.BackColor = Window;
            form.ForeColor = Text;
            Apply(form);
            form.HandleCreated += (s, e) => ApplyTitleBar(form, true);
        }

        private void Style(Control control, bool colorsOnly) {
            var button = control as Button;
            if (button != null) { StyleButton(button); return; }

            var link = control as LinkLabel;
            if (link != null) {
                link.LinkColor = Link;
                link.ActiveLinkColor = Link;
                link.VisitedLinkColor = Link;
                return;
            }

            var tabs = control as ThemedTabControl;
            if (tabs != null) { tabs.ApplyTheme(this); return; }

            var combo = control as ComboBox;
            if (combo != null) {
                combo.BackColor = Input;
                combo.ForeColor = InputText;
                if (colorsOnly) return;
                combo.FlatStyle = IsDark ? FlatStyle.Flat : FlatStyle.Standard;
                // The stock drop-down ignores BackColor, so the dark theme paints the items itself.
                combo.DrawItem -= DrawComboItem;
                combo.DrawItem += DrawComboItem;
                combo.DrawMode = IsDark ? DrawMode.OwnerDrawFixed : DrawMode.Normal;
                SetScrollbarTheme(combo, IsDark);
                return;
            }

            var textBox = control as TextBoxBase;
            if (textBox != null) {
                textBox.BackColor = Input;
                textBox.ForeColor = InputText;
                if (colorsOnly) return;
                var plain = control as TextBox;
                if (plain != null && plain.BorderStyle != BorderStyle.None)
                    plain.BorderStyle = IsDark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
                SetScrollbarTheme(textBox, IsDark);
                return;
            }

            var list = control as ListBox;
            if (list != null) {
                list.BackColor = Input;
                list.ForeColor = InputText;
                if (!colorsOnly) SetScrollbarTheme(list, IsDark);
                return;
            }

            var scrollable = control as ScrollableControl;
            if (!colorsOnly && scrollable != null && scrollable.AutoScroll) SetScrollbarTheme(scrollable, IsDark);
        }

        private static void DrawComboItem(object sender, DrawItemEventArgs e) {
            var combo = (ComboBox)sender;
            UiTheme theme = Current;
            bool highlighted = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
            using (var back = new SolidBrush(highlighted ? theme.Button : theme.Input))
                e.Graphics.FillRectangle(back, e.Bounds);
            if (e.Index < 0) return;
            string text = Convert.ToString(combo.Items[e.Index]);
            Rectangle bounds = Rectangle.Inflate(e.Bounds, -3, 0);
            TextRenderer.DrawText(e.Graphics, text, combo.Font, bounds, theme.InputText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string subAppName, string subIdList);

        // Switches the title bar between light and dark (Windows 10 1903 and later; ignored elsewhere).
        public static void ApplyTitleBar(Form form, bool dark) {
            if (form == null || !form.IsHandleCreated) return;
            try {
                int value = dark ? 1 : 0;
                if (DwmSetWindowAttribute(form.Handle, 20, ref value, sizeof(int)) != 0)
                    DwmSetWindowAttribute(form.Handle, 19, ref value, sizeof(int));
            } catch (DllNotFoundException) {
            } catch (EntryPointNotFoundException) { }
        }

        // Gives native scroll bars and drop-down lists their dark variant.
        private static void SetScrollbarTheme(Control control, bool dark) {
            Action apply = () => {
                try { SetWindowTheme(control.Handle, dark ? "DarkMode_Explorer" : null, null); }
                catch (DllNotFoundException) { }
                catch (EntryPointNotFoundException) { }
            };
            if (control.IsHandleCreated) { apply(); return; }
            EventHandler created = null;
            created = (s, e) => { control.HandleCreated -= created; apply(); };
            control.HandleCreated += created;
        }
    }

    // Rounded-rectangle drawing shared by the cards, buttons and tab pages.
    public static class Shape {
        public static GraphicsPath RoundRect(Rectangle rect, int radius) {
            var path = new GraphicsPath();
            int d = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
            if (d < 2) { path.AddRectangle(rect); return path; }
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        // The colour a control shows behind it: the nearest opaque BackColor up the parent chain.
        public static Color Backdrop(Control control) {
            for (Control c = control; c != null; c = c.Parent)
                if (c.BackColor.A == 255) return c.BackColor;
            return SystemColors.Control;
        }

        public static void PaintCard(Graphics g, Size size, Color backdrop, Color fill, Color border, int radius) {
            g.Clear(backdrop);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, size.Width - 1, size.Height - 1);
            using (GraphicsPath path = RoundRect(rect, radius)) {
                using (var brush = new SolidBrush(fill)) g.FillPath(brush, path);
                if (border.A != 0) using (var pen = new Pen(border)) g.DrawPath(pen, path);
            }
        }
    }

    // A panel with rounded corners; BackColor is the fill, BorderColor an optional outline.
    public class RoundedPanel : Panel {
        private Color borderColor = Color.Empty;
        public int Radius { get; set; }
        public Color BorderColor { get { return borderColor; } set { borderColor = value; Invalidate(); } }

        public RoundedPanel() {
            Radius = 12;
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaintBackground(PaintEventArgs e) {
            Shape.PaintCard(e.Graphics, Size, Parent == null ? SystemColors.Control : Shape.Backdrop(Parent),
                BackColor, borderColor, Radius);
        }
    }

    // The same rounded card for a TableLayoutPanel.
    public class RoundedTable : TableLayoutPanel {
        private Color borderColor = Color.Empty;
        public int Radius { get; set; }
        public Color BorderColor { get { return borderColor; } set { borderColor = value; Invalidate(); } }

        public RoundedTable() {
            Radius = 12;
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaintBackground(PaintEventArgs e) {
            Shape.PaintCard(e.Graphics, Size, Parent == null ? SystemColors.Control : Shape.Backdrop(Parent),
                BackColor, borderColor, Radius);
        }
    }

    // Paints any Button as a rounded, anti-aliased control with a smooth hover and press fade.
    // The button keeps its normal behaviour; only the drawing is replaced.
    public static class ButtonSkin {
        private sealed class State {
            public int Radius = 8;
            public bool Over, Down;
            public float Hover, Press;
        }

        private static readonly ConditionalWeakTable<Button, State> states = new ConditionalWeakTable<Button, State>();
        private static readonly List<Button> animating = new List<Button>();
        private static Timer timer;

        public static void Attach(Button button) {
            State existing;
            if (states.TryGetValue(button, out existing)) return;
            var state = new State();
            states.Add(button, state);

            try {
                typeof(Control).GetMethod("SetStyle", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(button,
                    new object[] { ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                        ControlStyles.OptimizedDoubleBuffer, true });
            } catch (Exception) { }

            button.Paint += Paint;
            button.MouseEnter += (s, e) => { state.Over = true; Animate(button); };
            button.MouseLeave += (s, e) => { state.Over = false; state.Down = false; Animate(button); };
            button.MouseDown += (s, e) => { state.Down = true; Animate(button); };
            button.MouseUp += (s, e) => { state.Down = false; Animate(button); };
            button.EnabledChanged += (s, e) => button.Invalidate();
            button.Disposed += (s, e) => animating.Remove(button);
        }

        public static void SetRadius(Button button, int radius) {
            State state;
            if (states.TryGetValue(button, out state)) { state.Radius = radius; button.Invalidate(); }
        }

        private static void Animate(Button button) {
            if (!animating.Contains(button)) animating.Add(button);
            if (timer == null) {
                timer = new Timer { Interval = 15 };
                timer.Tick += Tick;
            }
            timer.Start();
        }

        private static void Tick(object sender, EventArgs e) {
            for (int i = animating.Count - 1; i >= 0; i--) {
                Button button = animating[i];
                State state;
                if (button.IsDisposed || !states.TryGetValue(button, out state)) { animating.RemoveAt(i); continue; }
                bool settled = Step(ref state.Hover, state.Over ? 1f : 0f, 0.16f);
                settled &= Step(ref state.Press, state.Down ? 1f : 0f, 0.35f);
                button.Invalidate();
                if (settled) animating.RemoveAt(i);
            }
            if (animating.Count == 0) timer.Stop();
        }

        private static bool Step(ref float value, float target, float speed) {
            if (Math.Abs(value - target) <= speed) { value = target; return true; }
            value += value < target ? speed : -speed;
            return false;
        }

        private static void Paint(object sender, PaintEventArgs e) {
            var button = (Button)sender;
            State state;
            if (!states.TryGetValue(button, out state)) return;
            UiTheme theme = UiTheme.Current;
            Graphics g = e.Graphics;
            g.Clear(Shape.Backdrop(button.Parent ?? button));
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var rect = new Rectangle(0, 0, button.Width - 1, button.Height - 1);
            Color face = button.BackColor;
            if (face.A != 0) {
                if (button.Enabled) {
                    Color lift = theme.IsDark ? Color.White : Color.Black;
                    face = UiTheme.Mix(face, lift, 0.09f * state.Hover + 0.07f * state.Press);
                }
                using (GraphicsPath path = Shape.RoundRect(rect, state.Radius))
                using (var brush = new SolidBrush(face))
                    g.FillPath(brush, path);
            }

            if (button.BackgroundImage != null) DrawFitted(g, button.BackgroundImage, Rectangle.Inflate(rect, -8, -8));

            Color textColor = button.Enabled ? button.ForeColor : theme.Muted;
            TextRenderer.DrawText(g, button.Text, button.Font, button.ClientRectangle, textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);

            if (button.Focused && ShowFocusCues(button)) {
                using (GraphicsPath path = Shape.RoundRect(Rectangle.Inflate(rect, -2, -2), Math.Max(2, state.Radius - 2)))
                using (var pen = new Pen(theme.Link, 2f))
                    g.DrawPath(pen, path);
            }
        }

        // Keyboard focus is only shown after the user has used the keyboard, like native buttons.
        private static readonly PropertyInfo focusCues =
            typeof(Control).GetProperty("ShowFocusCues", BindingFlags.Instance | BindingFlags.NonPublic);

        private static bool ShowFocusCues(Button button) {
            try { return focusCues == null || (bool)focusCues.GetValue(button, null); }
            catch (Exception) { return true; }
        }

        private static void DrawFitted(Graphics g, Image image, Rectangle area) {
            if (area.Width <= 0 || area.Height <= 0) return;
            float scale = Math.Min((float)area.Width / image.Width, (float)area.Height / image.Height);
            int w = (int)(image.Width * scale), h = (int)(image.Height * scale);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(image, area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2, w, h);
        }
    }

    // A drop-down list whose border and arrow button follow the dark theme.
    // Items and the text area are painted by UiTheme (owner draw); the native frame is repainted here.
    public sealed class ThemedComboBox : ComboBox {
        private const int WM_PAINT = 0x000F;
        private const int WM_PRINT = 0x0317;
        private const int WM_PRINTCLIENT = 0x0318;

        protected override void WndProc(ref Message m) {
            base.WndProc(ref m);
            UiTheme theme = UiTheme.Current;
            if (!theme.IsDark || DropDownStyle != ComboBoxStyle.DropDownList) return;
            if (m.Msg == WM_PAINT) {
                using (Graphics g = Graphics.FromHwnd(Handle)) PaintFrame(g, theme);
            } else if (m.Msg == WM_PRINT || m.Msg == WM_PRINTCLIENT) {
                using (Graphics g = Graphics.FromHdc(m.WParam)) PaintFrame(g, theme);
            }
        }

        private void PaintFrame(Graphics g, UiTheme theme) {
            int buttonWidth = Math.Max(SystemInformation.VerticalScrollBarWidth, 16);
            var button = new Rectangle(Width - buttonWidth - 1, 1, buttonWidth, Height - 2);
            using (var fill = new SolidBrush(theme.Button)) g.FillRectangle(fill, button);
            using (var frame = new Pen(theme.Border)) g.DrawRectangle(frame, 0, 0, Width - 1, Height - 1);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = button.Left + button.Width / 2f, cy = button.Top + button.Height / 2f;
            using (var arrow = new Pen(theme.InputText, 1.6f)) {
                g.DrawLine(arrow, cx - 4, cy - 2, cx, cy + 2);
                g.DrawLine(arrow, cx, cy + 2, cx + 4, cy - 2);
            }
        }
    }

    // Tabs with an underlined active tab and a rounded page. Painted entirely here in both themes.
    public sealed class ThemedTabControl : TabControl {
        private const int PageInset = 5;
        private UiTheme theme = UiTheme.Current;
        private int hovered = -1;

        public ThemedTabControl() {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Padding = new Point(14, 4);
        }

        public void ApplyTheme(UiTheme value) {
            theme = value;
            Invalidate(true);
        }

        // Leaves room for the rounded page border so the page corners do not poke out of it.
        public override Rectangle DisplayRectangle {
            get {
                Rectangle body = PageBody();
                return new Rectangle(body.X + PageInset, body.Y + PageInset,
                    Math.Max(0, body.Width + 1 - 2 * PageInset), Math.Max(0, body.Height + 1 - 2 * PageInset));
            }
        }

        private Rectangle PageBody() {
            int headerBottom = 0;
            for (int i = 0; i < TabCount; i++) headerBottom = Math.Max(headerBottom, GetTabRect(i).Bottom);
            int top = headerBottom + 3;
            return new Rectangle(0, top, Math.Max(0, Width - 1), Math.Max(0, Height - top - 1));
        }

        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            int index = -1;
            for (int i = 0; i < TabCount; i++) if (GetTabRect(i).Contains(e.Location)) index = i;
            if (index != hovered) { hovered = index; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e) {
            base.OnMouseLeave(e);
            if (hovered != -1) { hovered = -1; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e) {
            Graphics g = e.Graphics;
            g.Clear(Shape.Backdrop(Parent ?? this));
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle body = PageBody();
            using (GraphicsPath path = Shape.RoundRect(body, 10)) {
                using (var fill = new SolidBrush(theme.Surface)) g.FillPath(fill, path);
                using (var border = new Pen(theme.Border)) g.DrawPath(border, path);
            }

            int headerBottom = body.Top - 3;
            using (var line = new Pen(theme.Border)) g.DrawLine(line, 0, headerBottom, Width - 1, headerBottom);

            g.SmoothingMode = SmoothingMode.None;
            for (int i = 0; i < TabCount; i++) {
                Rectangle rect = GetTabRect(i);
                bool selected = i == SelectedIndex;
                Color color = selected || i == hovered ? theme.Text : theme.Muted;
                TextRenderer.DrawText(g, TabPages[i].Text, Font, rect, color,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
                    TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                if (selected) {
                    using (var accent = new SolidBrush(theme.Link))
                        g.FillRectangle(accent, rect.X + 6, headerBottom - 1, rect.Width - 12, 3);
                }
            }
        }
    }
}
