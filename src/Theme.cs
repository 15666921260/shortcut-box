using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ShortcutBox
{
    public static class Ui
    {
        public static float Scale = 1f;

        public static void Init()
        {
            try { NativeMethods.SetProcessDPIAware(); }
            catch { }
            try
            {
                IntPtr dc = NativeMethods.GetDC(IntPtr.Zero);
                if (dc != IntPtr.Zero)
                {
                    int dpi = NativeMethods.GetDeviceCaps(dc, 88);
                    NativeMethods.ReleaseDC(IntPtr.Zero, dc);
                    if (dpi >= 72 && dpi <= 480) Scale = dpi / 96f;
                }
            }
            catch { Scale = 1f; }
            Theme.Init();
        }

        public static int S(float v)
        {
            return (int)Math.Round(v * Scale);
        }

        public static float SF(float v)
        {
            return v * Scale;
        }
    }

    public static class Theme
    {
        // Corner radii (design pixels at 96 DPI) — compact, VS Code-like proportions.
        public const float WindowRadius = 8f;
        public const float CardRadius = 8f;
        public const float TileRadius = 6f;
        public const float ControlRadius = 6f;

        // Base palette (values depend on DarkMode)
        public static Color Bg;
        public static Color Card;
        public static Color Border;
        public static Color Text;
        public static Color SubText;
        public static Color Faint;
        public static Color Accent;
        public static Color AccentHover;
        public static Color AccentDark;
        public static Color AccentText;
        public static Color AccentSoft;
        public static Color AccentSoftBorder;
        public static Color Hover;
        public static Color Danger;
        public static Color DangerSoft;
        public static Color DangerBorder;
        public static Color DangerPressed;
        public static Color DangerHoverBorder;

        // Controls / surfaces
        public static Color InputBg;
        public static Color InputBorder;
        public static Color ButtonBg;
        public static Color ButtonHover;
        public static Color ButtonPressed;
        public static Color ButtonBorder;
        public static Color ButtonBorderHover;
        public static Color ButtonDisabledBg;
        public static Color ButtonDisabledBorder;
        public static Color ButtonDisabledText;
        public static Color PrimaryDisabledBg;
        public static Color GhostHover;
        public static Color GhostPressed;
        public static Color TitleButtonHover;
        public static Color TitleButtonPressed;
        public static Color TitleClosePressed;
        public static Color ValueBg;
        public static Color ValueBorder;
        public static Color OptionHoverBg;
        public static Color ScrollbarThumb;
        public static Color ScrollbarThumbActive;
        public static Color DotOn;
        public static Color DotOff;

        // Context menu
        public static Color MenuBg;
        public static Color MenuBorder;
        public static Color MenuHover;
        public static Color MenuText;
        public static Color MenuSeparator;

        public static Font Font;
        public static Font FontBold;
        public static Font FontSmall;
        public static Font FontSmallBold;
        public static Font FontTitle;
        public static Font FontDialogTitle;
        public static Font FontButton;
        public static Font FontButtonSmall;
        public static Font FontLabel;
        public static Font FontEmptyTitle;
        public static Font FontLetter;
        public static Font FontGroupName;

        public static Image AppIconBitmap;
        public static Icon AppIcon;

        public static bool DarkMode { get; private set; }

        private static bool inited = false;
        private static bool paletteApplied = false;
        private static string currentFontFamily = "Microsoft YaHei UI";

        public static void Init()
        {
            if (inited) return;
            inited = true;

            CreateFonts("Microsoft YaHei UI");

            try { AppIconBitmap = IconService.CreateAppIconBitmap(); }
            catch { AppIconBitmap = null; }
            try { AppIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { AppIcon = null; }

            ApplyPalette(false);
        }

        private static void CreateFonts(string family)
        {
            currentFontFamily = family;
            Font = MakeFont(family, 9.5f, FontStyle.Regular);
            FontBold = MakeFont(family, 9.5f, FontStyle.Bold);
            FontSmall = MakeFont(family, 8.5f, FontStyle.Regular);
            FontSmallBold = MakeFont(family, 8.5f, FontStyle.Bold);
            FontTitle = MakeFont(family, 15f, FontStyle.Bold);
            FontDialogTitle = MakeFont(family, 13f, FontStyle.Bold);
            FontButton = MakeFont(family, 9.5f, FontStyle.Regular);
            FontButtonSmall = MakeFont(family, 9f, FontStyle.Regular);
            FontLabel = MakeFont(family, 9f, FontStyle.Regular);
            FontEmptyTitle = MakeFont(family, 11f, FontStyle.Bold);
            FontLetter = MakeFont(family, 19f, FontStyle.Bold);
            FontGroupName = MakeFont(family, 10.5f, FontStyle.Bold);
        }

        // Recreates the font set when the UI language (and thus preferred font family) changes.
        public static void SetLanguageFont(string family)
        {
            if (string.IsNullOrEmpty(family)) family = "Microsoft YaHei UI";
            if (inited && family == currentFontFamily) return;
            CreateFonts(family);
        }

        public static int MeasureTextWidth(string text, Font font)
        {
            Size sz = TextRenderer.MeasureText(text ?? "", font, new Size(2000, 200),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            return sz.Width;
        }

        public static void ApplyFontsRecursive(Control parent)
        {
            if (parent == null) return;
            parent.Font = Font;
            foreach (Control c in parent.Controls)
            {
                ModernButton mb = c as ModernButton;
                if (mb != null)
                {
                    mb.Font = mb.UseSmallFont ? FontButtonSmall : FontButton;
                }
                else if (c is RoundedTextBox)
                {
                    c.Font = Font;
                    ((RoundedTextBox)c).RefreshTheme();
                }
                else if (c is ThemedCheckBox)
                {
                    c.Font = FontSmall;
                }
                else if (c is TextBox)
                {
                    c.Font = Font;
                }
                if (c.HasChildren) ApplyFontsRecursive(c);
            }
        }

        public static void SetDark(bool dark)
        {
            if (paletteApplied && DarkMode == dark) return;
            ApplyPalette(dark);
        }

        private static Color C(int r, int g, int b)
        {
            return Color.FromArgb(255, r, g, b);
        }

        private static Color CA(int a, int r, int g, int b)
        {
            return Color.FromArgb(a, r, g, b);
        }

        private static void ApplyPalette(bool dark)
        {
            DarkMode = dark;
            paletteApplied = true;
            if (!dark)
            {
                Bg = C(244, 246, 251);
                Card = Color.White;
                Border = C(228, 232, 240);
                Text = C(30, 36, 51);
                SubText = C(118, 127, 150);
                Faint = C(157, 166, 186);
                Accent = C(76, 125, 255);
                AccentHover = C(93, 138, 255);
                AccentDark = C(58, 100, 224);
                AccentText = C(58, 100, 224);
                AccentSoft = C(235, 241, 255);
                AccentSoftBorder = C(197, 214, 255);
                Hover = C(241, 244, 250);
                Danger = C(226, 70, 75);
                DangerSoft = C(253, 238, 238);
                DangerBorder = C(240, 204, 206);
                DangerPressed = C(250, 220, 221);
                DangerHoverBorder = C(238, 172, 175);

                InputBg = Color.White;
                InputBorder = C(216, 222, 234);
                ButtonBg = Color.White;
                ButtonHover = C(247, 249, 253);
                ButtonPressed = C(232, 237, 247);
                ButtonBorder = Border;
                ButtonBorderHover = C(202, 212, 228);
                ButtonDisabledBg = C(248, 249, 252);
                ButtonDisabledBorder = C(231, 234, 241);
                ButtonDisabledText = C(181, 188, 202);
                PrimaryDisabledBg = C(188, 201, 243);
                GhostHover = C(234, 239, 247);
                GhostPressed = C(226, 233, 246);
                TitleButtonHover = C(232, 236, 245);
                TitleButtonPressed = C(215, 222, 236);
                TitleClosePressed = C(200, 52, 58);
                ValueBg = C(246, 248, 252);
                ValueBorder = C(234, 237, 244);
                OptionHoverBg = C(249, 251, 255);
                ScrollbarThumb = CA(105, 0x99, 0xA4, 0xBD);
                ScrollbarThumbActive = CA(150, 0x7C, 0x8A, 0xA8);
                DotOn = C(43, 182, 115);
                DotOff = C(196, 203, 218);

                MenuBg = Color.White;
                MenuBorder = C(219, 224, 235);
                MenuHover = C(235, 241, 255);
                MenuText = Text;
                MenuSeparator = C(230, 234, 241);
            }
            else
            {
                Bg = C(19, 23, 32);
                Card = C(27, 33, 46);
                Border = C(37, 44, 58);
                Text = C(232, 236, 245);
                SubText = C(154, 164, 186);
                Faint = C(106, 117, 140);
                Accent = C(95, 142, 255);
                AccentHover = C(117, 158, 255);
                AccentDark = C(74, 114, 232);
                AccentText = C(146, 181, 255);
                AccentSoft = C(33, 45, 72);
                AccentSoftBorder = C(61, 84, 134);
                Hover = C(32, 39, 54);
                Danger = C(255, 111, 116);
                DangerSoft = C(58, 36, 41);
                DangerBorder = C(98, 58, 64);
                DangerPressed = C(78, 44, 50);
                DangerHoverBorder = C(150, 80, 87);

                InputBg = C(24, 29, 40);
                InputBorder = C(50, 59, 77);
                ButtonBg = C(38, 45, 61);
                ButtonHover = C(46, 55, 74);
                ButtonPressed = C(32, 38, 52);
                ButtonBorder = C(46, 55, 72);
                ButtonBorderHover = C(70, 84, 110);
                ButtonDisabledBg = C(29, 35, 47);
                ButtonDisabledBorder = C(37, 44, 57);
                ButtonDisabledText = C(92, 103, 125);
                PrimaryDisabledBg = C(56, 70, 108);
                GhostHover = C(35, 42, 58);
                GhostPressed = C(44, 53, 72);
                TitleButtonHover = C(38, 46, 62);
                TitleButtonPressed = C(48, 58, 78);
                TitleClosePressed = C(200, 52, 58);
                ValueBg = C(22, 27, 38);
                ValueBorder = C(41, 49, 64);
                OptionHoverBg = C(34, 42, 58);
                ScrollbarThumb = CA(120, 0x5B, 0x66, 0x7E);
                ScrollbarThumbActive = CA(175, 0x8A, 0x99, 0xB8);
                DotOn = C(61, 214, 140);
                DotOff = C(76, 86, 108);

                MenuBg = C(30, 36, 50);
                MenuBorder = C(48, 57, 75);
                MenuHover = C(45, 55, 75);
                MenuText = Text;
                MenuSeparator = C(48, 57, 75);
            }
        }

        private static Font MakeFont(string family, float size, FontStyle style)
        {
            try
            {
                Font f = new Font(family, size, style, GraphicsUnit.Point);
                if (string.Equals(f.Name, family, StringComparison.OrdinalIgnoreCase)) return f;
                f.Dispose();
            }
            catch { }
            string[] fallbacks = new string[] { "Segoe UI", "Microsoft YaHei", "Yu Gothic UI", "Meiryo UI", "Malgun Gothic", "SimSun" };
            for (int i = 0; i < fallbacks.Length; i++)
            {
                try { return new Font(fallbacks[i], size, style, GraphicsUnit.Point); }
                catch { }
            }
            return new Font(FontFamily.GenericSansSerif, size, style, GraphicsUnit.Point);
        }

        public static GraphicsPath RoundPath(float x, float y, float w, float h, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (w <= 0 || h <= 0) return p;
            float d = Math.Min(radius * 2f, Math.Min(w, h));
            if (d <= 0.2f)
            {
                p.AddRectangle(new RectangleF(x, y, w, h));
                return p;
            }
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Color color, RectangleF rect, float radius)
        {
            using (GraphicsPath p = RoundPath(rect.X, rect.Y, rect.Width, rect.Height, radius))
            using (SolidBrush b = new SolidBrush(color))
                g.FillPath(b, p);
        }

        public static void DrawRound(Graphics g, Color color, RectangleF rect, float radius, float width)
        {
            using (GraphicsPath p = RoundPath(rect.X, rect.Y, rect.Width, rect.Height, radius))
            using (Pen pen = new Pen(color, width))
                g.DrawPath(pen, p);
        }

        // Re-applies background / text colors to custom and native child controls after a theme switch.
        public static void ApplyThemeRecursive(Control parent)
        {
            if (parent == null) return;
            foreach (Control c in parent.Controls)
            {
                RoundedTextBox rtb = c as RoundedTextBox;
                if (rtb != null)
                {
                    rtb.RefreshTheme();
                }
                else if (c is TextBox)
                {
                    c.BackColor = InputBg;
                    c.ForeColor = Text;
                }
                else
                {
                    c.BackColor = Bg;
                    c.ForeColor = Text;
                }
                if (c.HasChildren) ApplyThemeRecursive(c);
            }
        }

        public static void StyleMenu(ContextMenuStrip menu)
        {
            if (menu == null) return;
            menu.Font = Font;
            menu.BackColor = MenuBg;
            menu.ForeColor = MenuText;
            if (DarkMode)
                menu.Renderer = new ToolStripProfessionalRenderer(new ThemedMenuColorTable());
            else
                menu.Renderer = null;
            foreach (ToolStripItem item in menu.Items)
                item.ForeColor = MenuText;
        }
    }

    internal class ThemedMenuColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Theme.MenuBg; } }
        public override Color MenuBorder { get { return Theme.MenuBorder; } }
        public override Color MenuItemBorder { get { return Theme.MenuHover; } }
        public override Color MenuItemSelected { get { return Theme.MenuHover; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.MenuHover; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.MenuHover; } }
        public override Color MenuItemPressedGradientBegin { get { return Theme.MenuHover; } }
        public override Color MenuItemPressedGradientMiddle { get { return Theme.MenuHover; } }
        public override Color MenuItemPressedGradientEnd { get { return Theme.MenuHover; } }
        public override Color ImageMarginGradientBegin { get { return Theme.MenuBg; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.MenuBg; } }
        public override Color ImageMarginGradientEnd { get { return Theme.MenuBg; } }
        public override Color SeparatorDark { get { return Theme.MenuSeparator; } }
        public override Color SeparatorLight { get { return Theme.MenuBg; } }
    }
}
