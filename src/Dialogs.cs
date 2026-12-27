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
                check.Text = "同时在桌面创建分组入口";
                check.Checked = desktopDefault;
                check.Bounds = new Rectangle(Ui.S(24), textY + Ui.S(52), W - Ui.S(48), Ui.S(24));
                Controls.Add(check);
            }

            buttonY = H - Ui.S(52);
            int bh = Ui.S(36);
            int bw = Ui.S(88);
            okBtn = new ModernButton();
            okBtn.Kind = ButtonKind.Primary;
            okBtn.Text = "确定";
            okBtn.Bounds = new Rectangle(W - Ui.S(24) - bw, buttonY, bw, bh);
            okBtn.Click += delegate { Accept(); };
            Controls.Add(okBtn);

            cancelBtn = new ModernButton();
            cancelBtn.Kind = ButtonKind.Secondary;
            cancelBtn.Text = "取消";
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
                error = "名称不能为空";
                Invalidate();
                box.FocusInput();
                return;
            }
            if (text.Length > 40)
            {
                error = "名称不能超过 40 个字符";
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
            HeaderTitle = "更换图标";
            HeaderSubtitle = "为「" + targetName + "」选择新的图标";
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

            AddCard("从图片文件选择", "支持 PNG、JPG、ICO、BMP、GIF 图片", "图",
                IconPickAction.FromImage, W, y, cardH, gap);
            y += cardH + gap;
            AddCard("从程序或图标库提取", "支持 EXE、DLL、ICO 文件，可自由选择图标", "程",
                IconPickAction.FromProgram, W, y, cardH, gap);
            y += cardH + gap;
            if (canReset)
            {
                AddCard("恢复默认图标", "使用程序原本的图标", "↺",
                    IconPickAction.Reset, W, y, cardH, gap);
            }

            ModernButton cancel = new ModernButton();
            cancel.Kind = ButtonKind.Secondary;
            cancel.Text = "取消";
            cancel.Bounds = new Rectangle(W - Ui.S(24) - Ui.S(86), H - Ui.S(18) - Ui.S(36), Ui.S(86), Ui.S(36));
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
            HeaderTitle = "属性";
            HeaderSubtitle = "查看快捷方式的目标位置和安装目录";
            TitleFont = Theme.FontDialogTitle;
            HeaderHeightPx = 78;
            CenterOnOwner = true;

            int W = Ui.S(580);
            int H = Ui.S(430);
            ClientSize = new Size(W, H);

            installDir = ShellActions.GetInstallDirectory(item);
            labels = new string[] { "名称", "目标程序", "启动参数", "工作目录", "安装目录", "原始快捷方式" };
            values = new string[]
            {
                item.Name ?? "",
                item.Target ?? "",
                string.IsNullOrEmpty(item.Arguments) ? "（无）" : item.Arguments,
                string.IsNullOrEmpty(item.WorkingDirectory) ? "（未指定）" : item.WorkingDirectory,
                installDir.Length == 0 ? "（没有可查看的安装目录）" : installDir,
                string.IsNullOrEmpty(item.SourcePath) ? "（直接添加，不是来自快捷方式）" : item.SourcePath
            };

            int bh = Ui.S(36);
            int by = H - Ui.S(54);
            ModernButton closeBtn = new ModernButton();
            closeBtn.Kind = ButtonKind.Secondary;
            closeBtn.Text = "关闭";
            closeBtn.Bounds = new Rectangle(W - Ui.S(24) - Ui.S(68), by, Ui.S(68), bh);
            closeBtn.Click += delegate
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            Controls.Add(closeBtn);

            copyBtn = new ModernButton();
            copyBtn.Kind = ButtonKind.Secondary;
            copyBtn.Text = "复制目标路径";
            copyBtn.Bounds = new Rectangle(closeBtn.Left - Ui.S(8) - Ui.S(104), by, Ui.S(104), bh);
            copyBtn.Enabled = !string.IsNullOrEmpty(item.Target);
            copyBtn.Click += delegate
            {
                try
                {
                    Clipboard.SetText(item.Target ?? "");
                    copiedNote = "已复制目标路径到剪贴板";
                    Invalidate();
                }
                catch
                {
                    copiedNote = "复制失败，剪贴板暂时不可用";
                    Invalidate();
                }
            };
            Controls.Add(copyBtn);

            openBtn = new ModernButton();
            openBtn.Kind = ButtonKind.Primary;
            openBtn.Text = "打开安装目录";
            openBtn.Bounds = new Rectangle(copyBtn.Left - Ui.S(8) - Ui.S(120), by, Ui.S(120), bh);
            openBtn.Enabled = installDir.Length > 0;
            openBtn.Click += delegate { ShellActions.OpenInstallDirectory(item, this); };
            Controls.Add(openBtn);

            KeyPreview = true;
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
                Theme.FillRound(g, Theme.ValueBg, box, Ui.SF(8f));
                Theme.DrawRound(g, Theme.ValueBorder, box, Ui.SF(8f), 1f);
                Rectangle tr = new Rectangle((int)box.X + Ui.S(9), (int)box.Y, (int)box.Width - Ui.S(18), (int)box.Height);
                Color tc = (i == 4 && installDir.Length == 0) ? Theme.Faint : Theme.Text;
                TextRenderer.DrawText(g, values[i] ?? "", Theme.FontLabel, tr, tc,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            if (!string.IsNullOrEmpty(copiedNote))
            {
                int noteW = openBtn.Left - Ui.S(24) - Ui.S(10);
                TextRenderer.DrawText(g, copiedNote, Theme.FontSmall,
                    new Rectangle(Ui.S(24), openBtn.Top, noteW, openBtn.Height), Theme.AccentText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }
}
