using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ShortcutBox
{
    public class ManagerWindow : BaseForm
    {
        private readonly ShortcutBoxContext app;
        private GroupListControl list;
        private ModernButton newBtn, openBtn, entryBtn, renameBtn, iconBtn, deleteBtn;
        private TitleButton minBtn, closeBtn, themeBtn;
        private ToolTip tip;
        private ContextMenuStrip menu;
        private ToolStripMenuItem miNew, miOpen, miEntry, miRemoveEntry, miRename, miIcon, miDataFolder, miDelete;
        private ToolStripSeparator sepA, sep1, sep2, sepB;
        private Timer statusTimer;
        private string statusText = "";
        private bool statusError = false;

        public ManagerWindow(ShortcutBoxContext app, string selectGroupId)
        {
            this.app = app;
            HeaderHeightPx = 76;
            HeaderRightPaddingPx = 144;
            HeaderTitle = "快捷盒子";
            HeaderSubtitle = "把常用软件整理成桌面上的分类入口";
            HeaderIcon = Theme.AppIconBitmap;
            TitleFont = Theme.FontTitle;

            int W = Ui.S(660), H = Ui.S(500);
            ClientSize = new Size(W, H);
            Text = "快捷盒子";
            if (Theme.AppIcon != null) Icon = Theme.AppIcon;

            tip = new ToolTip();

            closeBtn = new TitleButton();
            closeBtn.Kind = TitleButtonKind.Close;
            closeBtn.Bounds = new Rectangle(W - Ui.S(48), Ui.S(14), Ui.S(34), Ui.S(30));
            closeBtn.Click += delegate { Close(); };
            Controls.Add(closeBtn);
            minBtn = new TitleButton();
            minBtn.Kind = TitleButtonKind.Minimize;
            minBtn.Bounds = new Rectangle(closeBtn.Left - Ui.S(38), Ui.S(14), Ui.S(34), Ui.S(30));
            minBtn.Click += delegate { WindowState = FormWindowState.Minimized; };
            Controls.Add(minBtn);
            themeBtn = new TitleButton();
            themeBtn.Kind = TitleButtonKind.Theme;
            themeBtn.Bounds = new Rectangle(minBtn.Left - Ui.S(38), Ui.S(14), Ui.S(34), Ui.S(30));
            themeBtn.Click += delegate { app.ToggleDarkMode(); };
            Controls.Add(themeBtn);
            tip.SetToolTip(closeBtn, "关闭");
            tip.SetToolTip(minBtn, "最小化");

            list = new GroupListControl();
            list.Bounds = new Rectangle(Ui.S(16), Ui.S(88), W - Ui.S(32), Ui.S(304));
            list.Items = app.Data.Groups;
            list.SelectionChanged += delegate { UpdateButtons(); };
            list.OpenRequested += delegate { OpenSelected(); };
            list.RenameRequested += delegate { RenameSelected(); };
            list.DeleteRequested += delegate { DeleteSelected(); };
            Controls.Add(list);

            int by = Ui.S(406);
            int bh = Ui.S(36);
            int gap = Ui.S(8);

            newBtn = CreateButton(ButtonKind.Primary, "＋ 新建分组", Ui.S(16), by, Ui.S(118), bh, Theme.FontButton);
            newBtn.Click += delegate { NewGroup(); };
            tip.SetToolTip(newBtn, "新建一个分类，并自动在桌面创建入口（Ctrl+N）");

            int x = W - Ui.S(16);
            deleteBtn = CreateButton(ButtonKind.Danger, "删除", 0, by, Ui.S(58), bh, Theme.FontButtonSmall);
            x -= Ui.S(58); deleteBtn.Left = x; x -= gap;
            deleteBtn.Click += delegate { DeleteSelected(); };

            iconBtn = CreateButton(ButtonKind.Secondary, "更换图标", 0, by, Ui.S(84), bh, Theme.FontButtonSmall);
            x -= Ui.S(84); iconBtn.Left = x; x -= gap;
            iconBtn.Click += delegate { IconSelected(); };
            tip.SetToolTip(iconBtn, "更换当前分组的图标");

            renameBtn = CreateButton(ButtonKind.Secondary, "重命名", 0, by, Ui.S(64), bh, Theme.FontButtonSmall);
            x -= Ui.S(64); renameBtn.Left = x; x -= gap;
            renameBtn.Click += delegate { RenameSelected(); };
            tip.SetToolTip(renameBtn, "重命名当前分组（F2）");

            entryBtn = CreateButton(ButtonKind.Secondary, "创建桌面入口", 0, by, Ui.S(104), bh, Theme.FontButtonSmall);
            x -= Ui.S(104); entryBtn.Left = x; x -= gap;
            entryBtn.Click += delegate { EntrySelected(); };

            openBtn = CreateButton(ButtonKind.Secondary, "打开分组", 0, by, Ui.S(84), bh, Theme.FontButtonSmall);
            x -= Ui.S(84); openBtn.Left = x; x -= gap;
            openBtn.Click += delegate { OpenSelected(); };
            tip.SetToolTip(openBtn, "打开选中的分组（双击或按 Enter 也可以）");

            menu = BuildMenu();
            Theme.StyleMenu(menu);
            list.ContextMenuStrip = menu;

            statusTimer = new Timer();
            statusTimer.Interval = 4000;
            statusTimer.Tick += delegate
            {
                statusTimer.Stop();
                statusText = "";
                statusError = false;
                InvalidateFooter();
            };

            KeyPreview = true;
            if (!string.IsNullOrEmpty(selectGroupId)) list.SelectGroup(selectGroupId);
            UpdateButtons();
            UpdateThemeTooltip();
        }

        private void UpdateThemeTooltip()
        {
            if (tip != null && themeBtn != null)
                tip.SetToolTip(themeBtn, Theme.DarkMode ? "切换到浅色模式" : "切换到深色模式");
        }

        protected override void OnThemeRefreshed()
        {
            UpdateThemeTooltip();
            Theme.StyleMenu(menu);
            InvalidateFooter();
        }

        private ModernButton CreateButton(ButtonKind kind, string text, int x, int y, int w, int h, Font font)
        {
            ModernButton b = new ModernButton();
            b.Kind = kind;
            b.Text = text;
            b.Font = font;
            b.Bounds = new Rectangle(x, y, w, h);
            Controls.Add(b);
            return b;
        }

        private ToolStripMenuItem MakeItem(string text, string shortcut, EventHandler handler)
        {
            ToolStripMenuItem mi = new ToolStripMenuItem(text);
            if (!string.IsNullOrEmpty(shortcut)) mi.ShortcutKeyDisplayString = shortcut;
            if (handler != null) mi.Click += handler;
            menu.Items.Add(mi);
            return mi;
        }

        private ContextMenuStrip BuildMenu()
        {
            menu = new ContextMenuStrip();
            menu.Font = Theme.Font;
            menu.ShowImageMargin = false;
            miNew = MakeItem("＋ 新建分组", null, delegate { NewGroup(); });
            sepA = new ToolStripSeparator();
            menu.Items.Add(sepA);
            miOpen = MakeItem("打开分组", "Enter", delegate { OpenSelected(); });
            miEntry = MakeItem("创建桌面入口", null, delegate { EntrySelected(); });
            miRemoveEntry = MakeItem("移除桌面入口", null, delegate { RemoveEntrySelected(); });
            sep1 = new ToolStripSeparator();
            menu.Items.Add(sep1);
            miRename = MakeItem("重命名", "F2", delegate { RenameSelected(); });
            miIcon = MakeItem("更换图标…", null, delegate { IconSelected(); });
            sep2 = new ToolStripSeparator();
            menu.Items.Add(sep2);
            miDataFolder = MakeItem("打开数据文件夹", null, delegate { ShellActions.OpenFolder(Storage.DataDir); });
            sepB = new ToolStripSeparator();
            menu.Items.Add(sepB);
            miDelete = MakeItem("删除分组", "Delete", delegate { DeleteSelected(); });
            menu.Opening += delegate
            {
                GroupData g = list.SelectedGroup;
                bool has = g != null;
                bool exists = has && DesktopEntryService.HasValidEntry(g);
                sepA.Visible = has;
                miOpen.Visible = has;
                miEntry.Visible = has;
                miEntry.Text = exists ? "更新桌面入口" : "创建桌面入口";
                miRemoveEntry.Visible = has && exists;
                sep1.Visible = has;
                miRename.Visible = has;
                miIcon.Visible = has;
                sep2.Visible = has;
                sepB.Visible = has;
                miDelete.Visible = has;
            };
            return menu;
        }

        private void SetStatus(string text, bool error)
        {
            statusText = text ?? "";
            statusError = error;
            if (statusTimer != null)
            {
                statusTimer.Stop();
                if (statusText.Length > 0) statusTimer.Start();
            }
            InvalidateFooter();
        }

        private void InvalidateFooter()
        {
            Invalidate(new Rectangle(0, Ui.S(448), Width, Height - Ui.S(448)));
        }

        protected override void PaintContent(Graphics g)
        {
            int y = Ui.S(458);
            int h = Ui.S(24);
            if (statusText.Length > 0)
            {
                Color c = statusError ? Theme.Danger : Theme.AccentText;
                TextRenderer.DrawText(g, statusText, Theme.FontSmall,
                    new Rectangle(Ui.S(22), y, Width - Ui.S(44), h), c,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            else
            {
                TextRenderer.DrawText(g, "双击打开分组  ·  右键更多操作  ·  数据保存在本机", Theme.FontSmall,
                    new Rectangle(Ui.S(22), y, Width - Ui.S(44), h), Theme.SubText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        public void RefreshData()
        {
            list.ReloadData();
            list.Invalidate();
            UpdateButtons();
        }

        public void SelectGroup(string id)
        {
            list.SelectGroup(id);
            UpdateButtons();
            list.Invalidate();
        }

        private void UpdateButtons()
        {
            GroupData g = list.SelectedGroup;
            bool has = g != null;
            openBtn.Enabled = has;
            entryBtn.Enabled = has;
            renameBtn.Enabled = has;
            iconBtn.Enabled = has;
            deleteBtn.Enabled = has;
            if (has)
            {
                bool exists = DesktopEntryService.HasValidEntry(g);
                entryBtn.Text = exists ? "更新入口" : "创建桌面入口";
                tip.SetToolTip(entryBtn, exists
                    ? "更新这个分组的桌面入口（名称、位置和图标）"
                    : "在桌面上为这个分组创建入口，双击即可打开");
            }
            else
            {
                entryBtn.Text = "创建桌面入口";
                tip.SetToolTip(entryBtn, "请先选择一个分组");
            }
        }

        // ---------- actions ----------

        private void NewGroup()
        {
            using (InputDialog dlg = new InputDialog("新建分组",
                "给分类起个名字，例如「办公软件」「开发工具」", "新分组", true, true))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                GroupData created = app.CreateGroup(dlg.Value, dlg.CreateDesktopEntry);
                if (created != null)
                {
                    list.SelectGroup(created.Id);
                    SetStatus("已创建分组「" + created.Name + "」，可在新窗口中添加快捷方式", false);
                }
            }
        }

        private void OpenSelected()
        {
            GroupData g = list.SelectedGroup;
            if (g == null) return;
            app.OpenGroup(g.Id);
        }

        private void EntrySelected()
        {
            GroupData g = list.SelectedGroup;
            if (g == null) return;
            bool existed = DesktopEntryService.HasValidEntry(g);
            try
            {
                string path = app.CreateOrUpdateDesktopEntry(g);
                SetStatus((existed ? "桌面入口已更新：" : "桌面入口已创建：") + Path.GetFileName(path), false);
            }
            catch (Exception ex)
            {
                SetStatus("创建桌面入口失败", true);
                MessageBox.Show(this, "创建桌面入口失败：\n" + ex.Message, "快捷盒子",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            UpdateButtons();
        }

        private void RemoveEntrySelected()
        {
            GroupData g = list.SelectedGroup;
            if (g == null || !DesktopEntryService.HasValidEntry(g)) return;
            DialogResult r = MessageBox.Show(this,
                "确定要移除桌面上的「" + g.Name + "」入口吗？\n\n分组和其中的快捷方式不受影响，之后可以随时重新创建入口。",
                "移除桌面入口", MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (r != DialogResult.OK) return;
            app.RemoveDesktopEntry(g);
            SetStatus("已移除桌面入口：「" + g.Name + "」", false);
            UpdateButtons();
        }

        private void RenameSelected()
        {
            GroupData g = list.SelectedGroup;
            if (g == null) return;
            using (InputDialog dlg = new InputDialog("重命名分组", "输入新的分组名称", g.Name, false, false))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                if (dlg.Value == g.Name) return;
                app.RenameGroup(g, dlg.Value);
                list.SelectGroup(g.Id);
                SetStatus("已重命名为「" + g.Name + "」", false);
            }
        }

        private void IconSelected()
        {
            GroupData g = list.SelectedGroup;
            if (g == null) return;
            if (app.ChooseGroupIcon(g, this))
            {
                list.Invalidate();
                SetStatus("已更换分组图标：「" + g.Name + "」", false);
            }
        }

        private void DeleteSelected()
        {
            GroupData g = list.SelectedGroup;
            if (g == null) return;
            DialogResult r = MessageBox.Show(this,
                "确定要删除分组「" + g.Name + "」吗？\n\n分组内的 " + g.Items.Count + " 个快捷方式记录会一并删除（不会卸载任何软件），桌面入口也会被移除。",
                "删除分组", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (r != DialogResult.OK) return;
            string name = g.Name;
            app.DeleteGroup(g);
            SetStatus("已删除分组：「" + name + "」", false);
        }

        // ---------- window events ----------

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            if (list != null)
            {
                list.Invalidate();
                UpdateButtons();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.N && e.Control)
            {
                NewGroup();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (statusTimer != null) statusTimer.Stop();
            app.OnManagerWindowClosed(this);
        }
    }
}
