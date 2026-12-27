using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ShortcutBox
{
    public class GroupWindow : BaseForm
    {
        private readonly ShortcutBoxContext app;
        private readonly GroupData group;
        private IconGrid grid;
        private ModernButton addBtn;
        private ModernButton entryBtn;
        private ModernButton iconBtn;
        private ModernButton manageBtn;
        private TitleButton minBtn;
        private TitleButton closeBtn;
        private TitleButton themeBtn;
        private ToolTip tip;
        private ContextMenuStrip menu;
        private ToolStripMenuItem miAdd, miOpen, miLocation, miAdmin, miRename, miChangeIcon, miResetIcon, miProps, miDelete;
        private ToolStripSeparator sepAdd, sep1, sep2, sep3;
        private Timer statusTimer;
        private string statusText = "";
        private bool statusError = false;

        public GroupWindow(ShortcutBoxContext app, GroupData group)
        {
            this.app = app;
            this.group = group;

            HeaderHeightPx = 72;
            HeaderRightPaddingPx = 144;
            Resizable = true;
            HeaderTitle = group.Name;
            HeaderIcon = IconService.GetGroupImage(group);
            TitleFont = Theme.FontTitle;
            HeaderSubtitle = BuildSubtitle();

            Rectangle wa0 = Screen.FromPoint(Cursor.Position).WorkingArea;
            int minW = MinTrackSize.Width;
            int minH = MinTrackSize.Height;
            int defW = Math.Max(minW, Math.Min(Ui.S(660), wa0.Width));
            int defH = Math.Max(minH, Math.Min(Ui.S(520), wa0.Height));
            int W = group.WindowWidth > 0 ? Math.Max(minW, Math.Min(group.WindowWidth, wa0.Width)) : defW;
            int H = group.WindowHeight > 0 ? Math.Max(minH, Math.Min(group.WindowHeight, wa0.Height)) : defH;
            ClientSize = new Size(W, H);
            Text = group.Name + " - 快捷盒子";
            if (Theme.AppIcon != null) Icon = Theme.AppIcon;

            tip = new ToolTip();

            // title bar buttons (positions are managed by LayoutChildren)
            closeBtn = new TitleButton();
            closeBtn.Kind = TitleButtonKind.Close;
            closeBtn.Click += delegate { Close(); };
            Controls.Add(closeBtn);
            minBtn = new TitleButton();
            minBtn.Kind = TitleButtonKind.Minimize;
            minBtn.Click += delegate { WindowState = FormWindowState.Minimized; };
            Controls.Add(minBtn);
            themeBtn = new TitleButton();
            themeBtn.Kind = TitleButtonKind.Theme;
            themeBtn.Click += delegate { app.ToggleDarkMode(); };
            Controls.Add(themeBtn);
            tip.SetToolTip(closeBtn, "关闭");
            tip.SetToolTip(minBtn, "最小化");

            // toolbar
            int tbY = Ui.S(78), tbH = Ui.S(34);
            addBtn = CreateButton(ButtonKind.Primary, "＋  添加", Ui.S(18), tbY, Ui.S(94), tbH);
            entryBtn = CreateButton(ButtonKind.Secondary, "创建桌面入口", Ui.S(120), tbY, Ui.S(112), tbH);
            iconBtn = CreateButton(ButtonKind.Secondary, "更换图标", Ui.S(240), tbY, Ui.S(88), tbH);
            manageBtn = CreateButton(ButtonKind.Ghost, "管理分组", 0, tbY, Ui.S(88), tbH);
            tip.SetToolTip(addBtn, "添加程序、快捷方式或文件（也可以直接把文件拖进窗口）");
            tip.SetToolTip(iconBtn, "更换当前分组的图标");
            tip.SetToolTip(manageBtn, "打开分组管理窗口");

            addBtn.Click += delegate { ShowAddDialog(); };
            entryBtn.Click += delegate { CreateEntry(); };
            iconBtn.Click += delegate
            {
                app.ChooseGroupIcon(group, this);
                RefreshHeaderIcon();
            };
            manageBtn.Click += delegate { app.ShowManager(group.Id); };

            // icon grid
            grid = new IconGrid();
            grid.Items = group.Items;
            grid.ImageProvider = delegate(ShortcutItem it) { return IconService.GetItemImage(it); };
            grid.FilesDropped += Grid_FilesDropped;
            grid.LaunchRequested += delegate { LaunchSelected(false); };
            grid.DeleteRequested += delegate { DeleteSelectedItem(); };
            grid.DataChanged += delegate
            {
                app.Save();
                UpdateHeaderSubtitle();
                SetStatus("已保存", false);
            };
            Controls.Add(grid);

            menu = BuildMenu();
            Theme.StyleMenu(menu);
            grid.ContextMenuStrip = menu;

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
            LayoutChildren();
            UpdateEntryButton();
            UpdateThemeTooltip();
        }

        private void LayoutChildren()
        {
            if (closeBtn == null) return;
            int W = ClientSize.Width, H = ClientSize.Height;
            closeBtn.Bounds = new Rectangle(W - Ui.S(48), Ui.S(14), Ui.S(34), Ui.S(30));
            minBtn.Bounds = new Rectangle(closeBtn.Left - Ui.S(38), Ui.S(14), Ui.S(34), Ui.S(30));
            if (themeBtn != null) themeBtn.Bounds = new Rectangle(minBtn.Left - Ui.S(38), Ui.S(14), Ui.S(34), Ui.S(30));
            if (manageBtn != null) manageBtn.Left = W - Ui.S(18) - Ui.S(88);
            if (grid != null)
            {
                int gh = Math.Max(Ui.S(80), H - Ui.S(120) - Ui.S(52));
                grid.Bounds = new Rectangle(Ui.S(16), Ui.S(120), W - Ui.S(32), gh);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutChildren();
        }

        protected override void OnUserBoundsChangeEnd()
        {
            if (group == null || WindowState != FormWindowState.Normal) return;
            if (Width < MinTrackSize.Width || Height < MinTrackSize.Height) return;
            if (group.WindowWidth != Width || group.WindowHeight != Height)
            {
                group.WindowWidth = Width;
                group.WindowHeight = Height;
                app.Save();
            }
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

        private string BuildSubtitle()
        {
            return group.Items.Count + " 个快捷方式  ·  双击图标打开";
        }

        private ModernButton CreateButton(ButtonKind kind, string text, int x, int y, int w, int h)
        {
            ModernButton b = new ModernButton();
            b.Kind = kind;
            b.Text = text;
            b.Font = Theme.FontButton;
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
            miAdd = MakeItem("＋  添加程序或快捷方式…", null, delegate { ShowAddDialog(); });
            sepAdd = new ToolStripSeparator();
            menu.Items.Add(sepAdd);
            miOpen = MakeItem("打开", "Enter", delegate { LaunchSelected(false); });
            miLocation = MakeItem("打开安装目录", null, delegate { OpenLocationSelected(); });
            miAdmin = MakeItem("以管理员身份运行", null, delegate { LaunchSelected(true); });
            sep1 = new ToolStripSeparator();
            menu.Items.Add(sep1);
            miRename = MakeItem("重命名", "F2", delegate { if (grid.SelectedIndex >= 0) grid.BeginRename(grid.SelectedIndex); });
            miChangeIcon = MakeItem("更换图标…", null, delegate { ChangeSelectedIcon(); });
            miResetIcon = MakeItem("恢复默认图标", null, delegate { ResetSelectedIcon(); });
            sep2 = new ToolStripSeparator();
            menu.Items.Add(sep2);
            miProps = MakeItem("属性…", null, delegate { ShowSelectedProperties(); });
            sep3 = new ToolStripSeparator();
            menu.Items.Add(sep3);
            miDelete = MakeItem("从分组中移除", "Delete", delegate { DeleteSelectedItem(); });
            menu.Opening += delegate
            {
                ShortcutItem it = grid.SelectedItem;
                bool has = it != null;
                miAdd.Visible = !has;
                sepAdd.Visible = !has;
                miOpen.Visible = has;
                miLocation.Visible = has;
                miAdmin.Visible = has;
                sep1.Visible = has;
                miRename.Visible = has;
                miChangeIcon.Visible = has;
                miResetIcon.Visible = has;
                miResetIcon.Visible = has && !string.IsNullOrEmpty(it.IconFile);
                sep2.Visible = has;
                miProps.Visible = has;
                sep3.Visible = has;
                miDelete.Visible = has;
            };
            return menu;
        }

        private void UpdateHeaderSubtitle()
        {
            HeaderSubtitle = BuildSubtitle();
            Invalidate();
        }

        private void RefreshHeaderIcon()
        {
            HeaderIcon = IconService.GetGroupImage(group);
            Invalidate();
        }

        private void UpdateEntryButton()
        {
            bool exists = DesktopEntryService.HasValidEntry(group);
            entryBtn.Text = exists ? "更新桌面入口" : "创建桌面入口";
            tip.SetToolTip(entryBtn, exists
                ? "更新这个分组在桌面上的入口（名称、位置和图标）"
                : "在桌面上创建当前分组的入口，双击即可打开本窗口");
        }

        public void OnGroupUpdated()
        {
            HeaderTitle = group.Name;
            HeaderIcon = IconService.GetGroupImage(group);
            Text = group.Name + " - 快捷盒子";
            UpdateHeaderSubtitle();
            UpdateEntryButton();
            Invalidate();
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
            int top = Math.Max(0, Height - Ui.S(52));
            Invalidate(new Rectangle(0, top, Width, Height - top));
        }

        protected override void PaintContent(Graphics g)
        {
            int y = Height - Ui.S(42);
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
                TextRenderer.DrawText(g, "双击打开  ·  拖动排序  ·  右键更多操作  ·  F2 重命名", Theme.FontSmall,
                    new Rectangle(Ui.S(22), y, Width - Ui.S(44), h), Theme.SubText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        // ---------- adding shortcuts ----------

        private void ShowAddDialog()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "添加快捷方式到「" + group.Name + "」";
                dlg.Multiselect = true;
                dlg.CheckFileExists = true;
                dlg.Filter = "快捷方式与程序|*.lnk;*.exe;*.url;*.bat;*.cmd;*.msi|所有文件|*.*";
                string desk = DesktopEntryService.GetDesktopDir();
                if (Directory.Exists(desk)) dlg.InitialDirectory = desk;
                if (dlg.ShowDialog(this) == DialogResult.OK) AddPaths(dlg.FileNames);
            }
        }

        private void Grid_FilesDropped(object sender, FilesDroppedEventArgs e)
        {
            AddPaths(e.Files);
        }

        public void AddPaths(string[] paths)
        {
            if (paths == null || paths.Length == 0) return;
            int added = 0, dup = 0, failed = 0;
            int lastAddedIndex = -1;
            foreach (string p in paths)
            {
                ShortcutItem item = null;
                try { item = ShortcutImporter.FromPath(p); }
                catch { item = null; }
                if (item == null) { failed++; continue; }
                if (IsDuplicate(item)) { dup++; continue; }
                group.Items.Add(item);
                added++;
                lastAddedIndex = group.Items.Count - 1;
            }
            if (added > 0)
            {
                app.Save();
                UpdateHeaderSubtitle();
                grid.ReloadItems();
                if (lastAddedIndex >= 0) grid.SelectIndex(lastAddedIndex);
                string msg = "已添加 " + added + " 个快捷方式";
                if (dup > 0) msg += "，跳过 " + dup + " 个重复项";
                if (failed > 0) msg += "，" + failed + " 个无法添加";
                SetStatus(msg, failed > 0);
            }
            else if (dup > 0)
            {
                SetStatus("这些快捷方式已经在当前分组中了", false);
            }
            else if (failed > 0)
            {
                SetStatus("有 " + failed + " 个文件无法添加", true);
            }
        }

        private bool IsDuplicate(ShortcutItem item)
        {
            foreach (ShortcutItem existing in group.Items)
            {
                if (existing == null) continue;
                if (string.Equals(existing.Target ?? "", item.Target ?? "", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(existing.Arguments ?? "", item.Arguments ?? "", StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        // ---------- launch / locate ----------

        private void LaunchSelected(bool asAdmin)
        {
            ShortcutItem it = grid.SelectedItem;
            if (it == null) return;
            if (ShellActions.TryLaunch(it, asAdmin, this))
                SetStatus("已打开：" + it.Name, false);
        }

        private void OpenLocationSelected()
        {
            ShortcutItem it = grid.SelectedItem;
            if (it == null) return;
            if (ShellActions.OpenInstallDirectory(it, this))
                SetStatus("已打开安装目录", false);
        }

        // ---------- icon / properties ----------

        private void ChangeSelectedIcon()
        {
            ShortcutItem it = grid.SelectedItem;
            if (it == null) return;
            if (app.ChooseItemIcon(it, this))
            {
                grid.Invalidate();
                SetStatus("已更换图标：" + it.Name, false);
            }
        }

        private void ResetSelectedIcon()
        {
            ShortcutItem it = grid.SelectedItem;
            if (it == null) return;
            IconService.ResetItemIcon(it);
            app.Save();
            grid.Invalidate();
            SetStatus("已恢复默认图标：" + it.Name, false);
        }

        private void ShowSelectedProperties()
        {
            ShortcutItem it = grid.SelectedItem;
            if (it == null) return;
            using (ItemPropertiesDialog dlg = new ItemPropertiesDialog(it))
                dlg.ShowDialog(this);
        }

        // ---------- delete ----------

        private void DeleteSelectedItem()
        {
            ShortcutItem it = grid.SelectedItem;
            if (it == null) return;
            DialogResult r = MessageBox.Show(this,
                "确定要从分组「" + group.Name + "」中移除「" + it.Name + "」吗？\n\n只会移除这个快捷方式，不会卸载对应软件。",
                "移除快捷方式", MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (r != DialogResult.OK) return;
            int idx = grid.SelectedIndex;
            string name = it.Name;
            IconService.DeleteItemIcon(it);
            group.Items.Remove(it);
            app.Save();
            grid.ReloadItems();
            if (group.Items.Count > 0) grid.SelectIndex(Math.Min(Math.Max(idx, 0), group.Items.Count - 1));
            UpdateHeaderSubtitle();
            SetStatus("已移除：" + name, false);
        }

        // ---------- desktop entry ----------

        private void CreateEntry()
        {
            try
            {
                string path = app.CreateOrUpdateDesktopEntry(group);
                SetStatus("桌面入口已准备好：" + Path.GetFileName(path), false);
            }
            catch (Exception ex)
            {
                SetStatus("创建桌面入口失败", true);
                MessageBox.Show(this, "创建桌面入口失败：\n" + ex.Message, "快捷盒子",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ---------- keyboard / close ----------

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape && !grid.IsEditing)
            {
                Close();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (statusTimer != null) statusTimer.Stop();
            app.OnGroupWindowClosed(this, group.Id);
        }
    }
}
