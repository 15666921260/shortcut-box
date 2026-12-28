using System;
using System.Drawing;
using System.Windows.Forms;

namespace ShortcutBox
{
    public class InputDialog : BaseForm
    {
        private RoundedTextBox box;
        private ThemedCheckBox check;
        private ModernButton okBtn;
        private ModernButton cancelBtn;
        private string error = "";
        private int buttonY = 0;

        public string Value { get; private set; }
        public bool CreateDesktopEntry { get; private set; }

        public InputDialog(string title, string subtitle, string initial, bool showDesktopOption, bool desktopDefault)
        {
            Value = "";
            CreateDesktopEntry = false;
            HeaderTitle = title;
            HeaderSubtitle = subtitle;
            TitleFont = Theme.FontDialogTitle;
            HeaderHeightPx = 78;
            CenterOnOwner = true;

            int W = Ui.S(430);
            int textY = Ui.S(88);
            int H = Ui.S(showDesktopOption ? 242 : 196);
            ClientSize = new Size(W, H);

            box = new RoundedTextBox();
            box.Bounds = new Rectangle(Ui.S(24), textY, W - Ui.S(48), Ui.S(40));
            box.MaxLength = 40;
            box.Text = initial ?? "";
            box.TextChanged += delegate
            {
                if (error.Length > 0)
                {
                    error = "";
                    Invalidate();
                }
            };
            Controls.Add(box);

            if (showDesktopOption)
            {
                check = new ThemedCheckBox();
                check.Text = Lang.T("new_group_checkbox");
                check.Checked = desktopDefault;
                check.Bounds = new Rectangle(Ui.S(24), textY + Ui.S(52), W - Ui.S(48), Ui.S(24));
                Controls.Add(check);
            }

            buttonY = H - Ui.S(52);
            int bh = Ui.S(36);
            int bw = Ui.S(92);
            okBtn = new ModernButton();
            okBtn.Kind = ButtonKind.Primary;
            okBtn.Text = Lang.T("ok");
            okBtn.Bounds = new Rectangle(W - Ui.S(24) - bw, buttonY, bw, bh);
            okBtn.Click += delegate { Accept(); };
            Controls.Add(okBtn);

            cancelBtn = new ModernButton();
            cancelBtn.Kind = ButtonKind.Secondary;
            cancelBtn.Text = Lang.T("cancel");
            cancelBtn.Bounds = new Rectangle(okBtn.Left - Ui.S(8) - bw, buttonY, bw, bh);
            cancelBtn.Click += delegate
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            Controls.Add(cancelBtn);

            KeyPreview = true;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            box.FocusInput();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                Accept();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        private void Accept()
        {
            string text = box.Text.Trim();
            if (text.Length == 0)
            {
                error = Lang.T("error_name_empty");
                Invalidate();
                box.FocusInput();
                return;
            }
            if (text.Length > 40)
            {
                error = Lang.T("error_name_long");
                Invalidate();
                box.FocusInput();
                return;
            }
            Value = text;
            CreateDesktopEntry = check != null && check.Checked;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void PaintContent(Graphics g)
        {
            if (error.Length > 0)
            {
                int errW = cancelBtn.Left - Ui.S(24) - Ui.S(10);
                TextRenderer.DrawText(g, error, Theme.FontSmall,
                    new Rectangle(Ui.S(24), buttonY, errW, okBtn.Height), Theme.Danger,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    public enum IconPickAction
    {
        Cancel,
        FromImage,
        FromProgram,
        Reset
    }

    public class IconPickerDialog : BaseForm
    {
        public IconPickAction Action { get; private set; }

        public IconPickerDialog(string targetName, bool canReset)
        {
            Action = IconPickAction.Cancel;
            HeaderTitle = Lang.T("icon_picker_title");
            HeaderSubtitle = Lang.F("icon_picker_subtitle", targetName);
            TitleFont = Theme.FontDialogTitle;
            HeaderHeightPx = 78;
            CenterOnOwner = true;

            int W = Ui.S(450);
            int cardH = Ui.S(62);
            int gap = Ui.S(8);
            int y = Ui.S(86);
            int count = canReset ? 3 : 2;
            int H = y + count * cardH + (count - 1) * gap + Ui.S(16) + Ui.S(36) + Ui.S(18);
            ClientSize = new Size(W, H);

            AddCard(Lang.T("icon_opt_image_title"), Lang.T("icon_opt_image_sub"), Lang.T("icon_opt_image_glyph"),
                IconPickAction.FromImage, W, y, cardH, gap);
            y += cardH + gap;
            AddCard(Lang.T("icon_opt_program_title"), Lang.T("icon_opt_program_sub"), Lang.T("icon_opt_program_glyph"),
                IconPickAction.FromProgram, W, y, cardH, gap);
            y += cardH + gap;
            if (canReset)
            {
                AddCard(Lang.T("icon_opt_reset_title"), Lang.T("icon_opt_reset_sub"), Lang.T("icon_opt_reset_glyph"),
                    IconPickAction.Reset, W, y, cardH, gap);
            }

            ModernButton cancel = new ModernButton();
            cancel.Kind = ButtonKind.Secondary;
            cancel.Text = Lang.T("cancel");
            cancel.Bounds = new Rectangle(W - Ui.S(24) - Ui.S(92), H - Ui.S(18) - Ui.S(36), Ui.S(92), Ui.S(36));
            cancel.Click += delegate
            {
                Action = IconPickAction.Cancel;
                DialogResult = DialogResult.Cancel;
                Close();
            };
            Controls.Add(cancel);
            KeyPreview = true;
        }

        private void AddCard(string title, string subtitle, string glyph, IconPickAction action,
            int W, int y, int cardH, int gap)
        {
            OptionCard card = new OptionCard();
            card.Title = title;
            card.Subtitle = subtitle;
            card.Glyph = glyph;
            card.Bounds = new Rectangle(Ui.S(24), y, W - Ui.S(48), cardH);
            card.Click += delegate
            {
                Action = action;
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(card);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Action = IconPickAction.Cancel;
                DialogResult = DialogResult.Cancel;
                Close();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }
    }

    public class ItemPropertiesDialog : BaseForm
    {
        private readonly ShortcutItem item;
        private readonly string[] labels;
        private readonly string[] values;
        private readonly string installDir;
        private ModernButton openBtn;
        private ModernButton copyBtn;
        private string copiedNote = "";

        public ItemPropertiesDialog(ShortcutItem item)
        {
            this.item = item;
            HeaderTitle = Lang.T("props_title");
            HeaderSubtitle = Lang.T("props_subtitle");
            TitleFont = Theme.FontDialogTitle;
            HeaderHeightPx = 78;
            CenterOnOwner = true;

            int W = Ui.S(580);
            int H = Ui.S(430);
            ClientSize = new Size(W, H);

            installDir = ShellActions.GetInstallDirectory(item);
            labels = new string[]
            {
                Lang.T("prop_name"), Lang.T("prop_target"), Lang.T("prop_args"),
                Lang.T("prop_workdir"), Lang.T("prop_installdir"), Lang.T("prop_source")
            };
            values = new string[]
            {
                item.Name ?? "",
                item.Target ?? "",
                string.IsNullOrEmpty(item.Arguments) ? Lang.T("prop_none_args") : item.Arguments,
                string.IsNullOrEmpty(item.WorkingDirectory) ? Lang.T("prop_none_workdir") : item.WorkingDirectory,
                installDir.Length == 0 ? Lang.T("prop_no_installdir") : installDir,
                string.IsNullOrEmpty(item.SourcePath) ? Lang.T("prop_no_source") : item.SourcePath
            };

            int bh = Ui.S(36);
            int by = H - Ui.S(54);
            ModernButton closeBtn = new ModernButton();
            closeBtn.Kind = ButtonKind.Secondary;
            closeBtn.Text = Lang.T("close");
            FitButton(closeBtn, 68, 28);
            closeBtn.Bounds = new Rectangle(W - Ui.S(24) - closeBtn.Width, by, closeBtn.Width, bh);
            closeBtn.Click += delegate
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            Controls.Add(closeBtn);

            copyBtn = new ModernButton();
            copyBtn.Kind = ButtonKind.Secondary;
            copyBtn.Text = Lang.T("props_copy_target");
            FitButton(copyBtn, 96, 28);
            copyBtn.Bounds = new Rectangle(closeBtn.Left - Ui.S(8) - copyBtn.Width, by, copyBtn.Width, bh);
            copyBtn.Enabled = !string.IsNullOrEmpty(item.Target);
            copyBtn.Click += delegate
            {
                try
                {
                    Clipboard.SetText(item.Target ?? "");
                    copiedNote = Lang.T("props_copied");
                    Invalidate();
                }
                catch
                {
                    copiedNote = Lang.T("props_copy_failed");
                    Invalidate();
                }
            };
            Controls.Add(copyBtn);

            openBtn = new ModernButton();
            openBtn.Kind = ButtonKind.Primary;
            openBtn.Text = Lang.T("open_install_dir");
            FitButton(openBtn, 112, 28);
            openBtn.Bounds = new Rectangle(copyBtn.Left - Ui.S(8) - openBtn.Width, by, openBtn.Width, bh);
            openBtn.Enabled = installDir.Length > 0;
            openBtn.Click += delegate { ShellActions.OpenInstallDirectory(item, this); };
            Controls.Add(openBtn);

            KeyPreview = true;
        }

        private static void FitButton(ModernButton b, int minDesignWidth, int padDesign)
        {
            int textW = Theme.MeasureTextWidth(b.Text, b.Font);
            b.Width = Math.Max(Ui.S(minDesignWidth), textW + Ui.S(padDesign));
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void PaintContent(Graphics g)
        {
            int W = ClientSize.Width;
            int rowStep = Ui.S(46);
            for (int i = 0; i < labels.Length; i++)
            {
                int y = Ui.S(82) + i * rowStep;
                TextRenderer.DrawText(g, labels[i], Theme.FontSmall,
                    new Rectangle(Ui.S(24), y, W - Ui.S(48), Ui.S(17)), Theme.SubText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                RectangleF box = new RectangleF(Ui.S(24), y + Ui.S(17), W - Ui.S(48), Ui.S(27));
                Theme.FillRound(g, Theme.ValueBg, box, Ui.SF(Theme.TileRadius));
                Theme.DrawRound(g, Theme.ValueBorder, box, Ui.SF(Theme.TileRadius), 0.8f);
                Rectangle tr = new Rectangle((int)box.X + Ui.S(9), (int)box.Y, (int)box.Width - Ui.S(18), (int)box.Height);
                Color tc = (i == 4 && installDir.Length == 0) ? Theme.Faint : Theme.Text;
                TextRenderer.DrawText(g, values[i] ?? "", Theme.FontLabel, tr, tc,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            if (!string.IsNullOrEmpty(copiedNote))
            {
                int noteW = openBtn.Left - Ui.S(24) - Ui.S(10);
                TextRenderer.DrawText(g, copiedNote, Theme.FontSmall,
                    new Rectangle(Ui.S(24), openBtn.Top, Math.Max(10, noteW), openBtn.Height), Theme.AccentText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }
}
