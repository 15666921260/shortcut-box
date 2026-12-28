using System;
using System.Drawing;
using System.Drawing.Drawing2D;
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
        private TitleButton langBtn;
        private TitleButton exitBtn;
        private ContextMenuStrip langMenu;
        private ToolStripMenuItem[] langItems;
        private ToolTip tip;
        private ContextMenuStrip menu;
        private ToolStripMenuItem miAdd, miOpen, miLocation, miAdmin, miRename, miChangeIcon, miResetIcon, miProps, miDelete;
        private ToolStripSeparator sepAdd, sep1, sep2, sep3;
        private Timer statusTimer;
        private string statusText = "";
        private bool statusError = false;
        private bool fileDragOver = false;

        public GroupWindow(ShortcutBoxContext app, GroupData group)
        {
            this.app = app;
            this.group = group;

            HeaderHeightPx = 72;
            HeaderRightPaddingPx = 220;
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
            langBtn = new TitleButton();
            langBtn.Kind = TitleButtonKind.Language;
            langBtn.Click += delegate { ShowLanguageMenu(); };
            Controls.Add(langBtn);
            exitBtn = new TitleButton();
            exitBtn.Kind = TitleButtonKind.Exit;
            exitBtn.Click += delegate { app.ExitApplication(); };
            Controls.Add(exitBtn);
            langMenu = BuildLanguageMenu();

            // toolbar (texts and widths are set in UpdateTexts / LayoutChildren)
            int tbY = Ui.S(78), tbH = Ui.S(34);
            addBtn = CreateButton(ButtonKind.Primary, Ui.S(18), tbY, Ui.S(88), tbH);
            entryBtn = CreateButton(ButtonKind.Secondary, Ui.S(114), tbY, Ui.S(112), tbH);
            iconBtn = CreateButton(ButtonKind.Secondary, Ui.S(234), tbY, Ui.S(88), tbH);
            manageBtn = CreateButton(ButtonKind.Ghost, 0, tbY, Ui.S(88), tbH);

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
            grid.LaunchRequested += delegate { LaunchSelected(false); };
            grid.DeleteRequested += delegate { DeleteSelectedItem(); };
            grid.DataChanged += delegate
            {
                app.Save();
                UpdateHeaderSubtitle();
                SetStatus(Lang.T("status_saved"), false);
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
            UpdateTexts();
            LayoutChildren();
            // Accept files dragged from Explorer / the desktop anywhere on the group window.
            EnableFileDrop(this);
        }

        private ContextMenuStrip BuildLanguageMenu()
        {
            ContextMenuStrip m = new ContextMenuStrip();
            m.Font = Theme.Font;
            m.ShowImageMargin = false;
            langItems = new ToolStripMenuItem[Lang.Codes.Length];
            for (int i = 0; i < Lang.Codes.Length; i++)
            {
                string code = Lang.Codes[i];
                ToolStripMenuItem mi = new ToolStripMenuItem();
                mi.Click += delegate { app.SetLanguage(code); };
                langItems[i] = mi;
                m.Items.Add(mi);
            }
            m.Opening += delegate { UpdateLanguageMenuItems(); };
            Theme.StyleMenu(m);
            return m;
        }

        private void UpdateLanguageMenuItems()
        {
            if (langItems == null) return;
            for (int i = 0; i < langItems.Length; i++)
            {
                string code = Lang.Codes[i];
                string mark = code == Lang.Current ? "✓  " : "    ";
                langItems[i].Text = mark + Lang.NativeName(code);
            }
        }

        private void ShowLanguageMenu()
        {
            UpdateLanguageMenuItems();
            Theme.StyleMenu(langMenu);
            langMenu.Show(langBtn, new Point(0, langBtn.Height + Ui.S(4)));
        }

        private void UpdateTexts()
        {
            Text = group.Name + " - " + Lang.T("app_name");
            addBtn.Text = Lang.T("btn_add");
            iconBtn.Text = Lang.T("btn_change_group_icon");
            manageBtn.Text = Lang.T("btn_manage_group");
            UpdateEntryButton();
            HeaderSubtitle = BuildSubtitle();

            tip.SetToolTip(closeBtn, Lang.T("close"));
            tip.SetToolTip(minBtn, Lang.T("minimize"));
            tip.SetToolTip(exitBtn, Lang.T("exit_tooltip"));
            tip.SetToolTip(addBtn, Lang.T("tip_add"));
            tip.SetToolTip(iconBtn, Lang.T("tip_group_icon"));
            tip.SetToolTip(manageBtn, Lang.T("tip_manage"));
            UpdateThemeTooltip();
            UpdateLanguageTooltip();

            miAdd.Text = Lang.T("menu_add_item");
            miOpen.Text = Lang.T("menu_open");
            miLocation.Text = Lang.T("open_install_dir");
            miAdmin.Text = Lang.T("menu_run_admin");
            miRename.Text = Lang.T("menu_rename");
            miChangeIcon.Text = Lang.T("menu_change_icon");
            miResetIcon.Text = Lang.T("menu_reset_icon");
            miProps.Text = Lang.T("menu_properties");
            miDelete.Text = Lang.T("menu_remove_item");
            UpdateLanguageMenuItems();
        }

        private void LayoutChildren()
        {
            if (closeBtn == null) return;
            int W = ClientSize.Width, H = ClientSize.Height;
            closeBtn.Bounds = new Rectangle(W - Ui.S(48), Ui.S(14), Ui.S(34), Ui.S(30));
            minBtn.Bounds = new Rectangle(closeBtn.Left - Ui.S(38), Ui.S(14), Ui.S(34), Ui.S(30));
            if (themeBtn != null) themeBtn.Bounds = new Rectangle(minBtn.Left - Ui.S(38), Ui.S(14), Ui.S(34), Ui.S(30));
            if (langBtn != null) langBtn.Bounds = new Rectangle(themeBtn.Left - Ui.S(38), Ui.S(14), Ui.S(34), Ui.S(30));
            if (exitBtn != null) exitBtn.Bounds = new Rectangle(langBtn.Left - Ui.S(38), Ui.S(14), Ui.S(34), Ui.S(30));

            if (addBtn != null && entryBtn != null && iconBtn != null && manageBtn != null)
            {
                int tbY = Ui.S(78), gap = Ui.S(8), x = Ui.S(18);
                FitButton(addBtn, 88, 28);
                addBtn.Location = new Point(x, tbY);
                x = addBtn.Right + gap;
                FitButton(entryBtn, 88, 28);
                entryBtn.Location = new Point(x, tbY);
                x = entryBtn.Right + gap;
                FitButton(iconBtn, 76, 28);
                iconBtn.Location = new Point(x, tbY);
                FitButton(manageBtn, 84, 24);
                manageBtn.Location = new Point(W - Ui.S(18) - manageBtn.Width, tbY);
            }
            if (grid != null)
            {
                int gh = Math.Max(Ui.S(80), H - Ui.S(120) - Ui.S(52));
                grid.Bounds = new Rectangle(Ui.S(16), Ui.S(120), W - Ui.S(32), gh);
            }
        }

        private static void FitButton(ModernButton b, int minDesignWidth, int padDesign)
        {
            int textW = Theme.MeasureTextWidth(b.Text, b.Font);
            b.Width = Math.Max(Ui.S(minDesignWidth), textW + Ui.S(padDesign));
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
                tip.SetToolTip(themeBtn, Theme.DarkMode ? Lang.T("theme_to_light") : Lang.T("theme_to_dark"));
        }

        private void UpdateLanguageTooltip()
        {
            if (tip != null && langBtn != null)
                tip.SetToolTip(langBtn, Lang.F("language_tooltip", Lang.NativeName(Lang.Current)));
        }

        protected override void OnThemeRefreshed()
        {
            UpdateThemeTooltip();
            Theme.StyleMenu(menu);
            Theme.StyleMenu(langMenu);
            InvalidateFooter();
        }

        protected override void OnLanguageChanged()
        {
            UpdateTexts();
            LayoutChildren();
            Theme.StyleMenu(menu);
            Theme.StyleMenu(langMenu);
            InvalidateFooter();
        }

        private string BuildSubtitle()
        {
            return Lang.F("group_subtitle", group.Items.Count);
        }

        private ModernButton CreateButton(ButtonKind kind, int x, int y, int w, int h)
        {
            ModernButton b = new ModernButton();
            b.Kind = kind;
            b.Font = Theme.FontButton;
            b.Bounds = new Rectangle(x, y, w, h);
            Controls.Add(b);
            return b;
        }

        private ToolStripMenuItem MakeItem(string shortcut, EventHandler handler)
        {
            ToolStripMenuItem mi = new ToolStripMenuItem();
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
            miAdd = MakeItem(null, delegate { ShowAddDialog(); });
            sepAdd = new ToolStripSeparator();
            menu.Items.Add(sepAdd);
            miOpen = MakeItem("Enter", delegate { LaunchSelected(false); });
            miLocation = MakeItem(null, delegate { OpenLocationSelected(); });
            miAdmin = MakeItem(null, delegate { LaunchSelected(true); });
            sep1 = new ToolStripSeparator();
            menu.Items.Add(sep1);
            miRename = MakeItem("F2", delegate { if (grid.SelectedIndex >= 0) grid.BeginRename(grid.SelectedIndex); });
            miChangeIcon = MakeItem(null, delegate { ChangeSelectedIcon(); });
            miResetIcon = MakeItem(null, delegate { ResetSelectedIcon(); });
            sep2 = new ToolStripSeparator();
            menu.Items.Add(sep2);
            miProps = MakeItem(null, delegate { ShowSelectedProperties(); });
            sep3 = new ToolStripSeparator();
            menu.Items.Add(sep3);
            miDelete = MakeItem("Delete", delegate { DeleteSelectedItem(); });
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
            entryBtn.Text = exists ? Lang.T("btn_update_entry") : Lang.T("btn_create_entry");
            tip.SetToolTip(entryBtn, exists ? Lang.T("entry_tip_update") : Lang.T("entry_tip_create"));
        }

        public void OnGroupUpdated()
        {
            HeaderTitle = group.Name;
            HeaderIcon = IconService.GetGroupImage(group);
            Text = group.Name + " - " + Lang.T("app_name");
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
                TextRenderer.DrawText(g, Lang.T("footer_group"), Theme.FontSmall,
                    new Rectangle(Ui.S(22), y, Width - Ui.S(44), h), Theme.SubText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            if (fileDragOver)
            {
                RectangleF r = new RectangleF(2.5f, 2.5f, Width - 5f, Height - 5f);
                using (GraphicsPath p = Theme.RoundPath(r.X, r.Y, r.Width, r.Height, Ui.SF(Theme.WindowRadius)))
                using (Pen pen = new Pen(Color.FromArgb(200, Theme.Accent), 1.6f))
                    g.DrawPath(pen, p);
            }
        }

        // ---------- file drag & drop (copy only) ----------

        // Every control on the window becomes a drop target that forwards to the same handlers,
        // so a shortcut or EXE can be dropped on the header, toolbar, grid or empty margins.
        private void EnableFileDrop(Control control)
        {
            if (control == null) return;
            control.AllowDrop = true;
            control.DragEnter += FileDragEnter;
            control.DragOver += FileDragOver;
            control.DragLeave += FileDragLeave;
            control.DragDrop += FileDragDrop;
            foreach (Control child in control.Controls) EnableFileDrop(child);
        }

        private static bool CanAcceptFileDrop(DragEventArgs e)
        {
            // Only accept drops that allow Copy; never request Move, so the source file is untouched.
            return e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop)
                && (e.AllowedEffect & DragDropEffects.Copy) != 0;
        }

        private void FileDragEnter(object sender, DragEventArgs e)
        {
            if (CanAcceptFileDrop(e))
            {
                e.Effect = DragDropEffects.Copy;
                SetFileDragVisual(true);
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }

        private void FileDragOver(object sender, DragEventArgs e)
        {
            if (CanAcceptFileDrop(e))
            {
                e.Effect = DragDropEffects.Copy;
                if (!fileDragOver) SetFileDragVisual(true);
            }
            else
            {
                e.Effect = DragDropEffects.None;
                if (fileDragOver) SetFileDragVisual(false);
            }
        }

        private void FileDragLeave(object sender, EventArgs e)
        {
            // Moving between child controls raises Leave then Enter; Enter turns the overlay on again.
            SetFileDragVisual(false);
        }

        private void FileDragDrop(object sender, DragEventArgs e)
        {
            SetFileDragVisual(false);
            if (!CanAcceptFileDrop(e)) return;
            e.Effect = DragDropEffects.Copy;
            try
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0) AddPaths(files);
            }
            catch { }
        }

        private void SetFileDragVisual(bool on)
        {
            if (fileDragOver == on) return;
            fileDragOver = on;
            if (grid != null) grid.SetFileDragOver(on);
            Invalidate();
        }

        // ---------- adding shortcuts ----------

        private void ShowAddDialog()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = Lang.F("add_dialog_title", group.Name);
                dlg.Multiselect = true;
                dlg.CheckFileExists = true;
                dlg.Filter = Lang.T("add_dialog_filter");
                string desk = DesktopEntryService.GetDesktopDir();
                if (Directory.Exists(desk)) dlg.InitialDirectory = desk;
                if (dlg.ShowDialog(this) == DialogResult.OK) AddPaths(dlg.FileNames);
            }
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
                item.Slot = Storage.NextFreeSlot(group.Items);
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
                string msg = Lang.F("status_added", added);
                if (dup > 0) msg += Lang.F("status_added_dup", dup);
                if (failed > 0) msg += Lang.F("status_added_fail", failed);
                SetStatus(msg, failed > 0);
            }
            else if (dup > 0)
            {
                SetStatus(Lang.T("status_all_duplicates"), false);
            }
            else if (failed > 0)
            {
                SetStatus(Lang.F("status_some_failed", failed), true);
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
                SetStatus(Lang.F("status_opened", it.Name), false);
        }

        private void OpenLocationSelected()
        {
            ShortcutItem it = grid.SelectedItem;
            if (it == null) return;
            if (ShellActions.OpenInstallDirectory(it, this))
                SetStatus(Lang.T("status_install_opened"), false);
        }

        // ---------- icon / properties ----------

        private void ChangeSelectedIcon()
        {
            ShortcutItem it = grid.SelectedItem;
            if (it == null) return;
            if (app.ChooseItemIcon(it, this))
            {
                grid.Invalidate();
                SetStatus(Lang.F("status_icon_changed", it.Name), false);
            }
        }

        private void ResetSelectedIcon()
        {
            ShortcutItem it = grid.SelectedItem;
            if (it == null) return;
            IconService.ResetItemIcon(it);
            app.Save();
            grid.Invalidate();
            SetStatus(Lang.F("status_icon_reset", it.Name), false);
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
                Lang.F("confirm_remove_item", group.Name, it.Name),
                Lang.T("confirm_remove_item_title"), MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (r != DialogResult.OK) return;
            int idx = grid.SelectedIndex;
            string name = it.Name;
            IconService.DeleteItemIcon(it);
            group.Items.Remove(it);
            app.Save();
            grid.ReloadItems();
            if (group.Items.Count > 0) grid.SelectIndex(Math.Min(Math.Max(idx, 0), group.Items.Count - 1));
            UpdateHeaderSubtitle();
            SetStatus(Lang.F("status_removed", name), false);
        }

        // ---------- desktop entry ----------

        private void CreateEntry()
        {
            try
            {
                string path = app.CreateOrUpdateDesktopEntry(group);
                SetStatus(Lang.F("status_entry_ready", Path.GetFileName(path)), false);
            }
            catch (Exception ex)
            {
                SetStatus(Lang.T("status_entry_failed"), true);
                MessageBox.Show(this, Lang.F("create_entry_failed", ex.Message), Lang.T("app_name"),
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
