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
        private TitleButton minBtn, closeBtn, themeBtn, langBtn, exitBtn;
        private ContextMenuStrip langMenu;
        private ToolStripMenuItem[] langItems;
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
            HeaderRightPaddingPx = 220;
            HeaderIcon = Theme.AppIconBitmap;
            TitleFont = Theme.FontTitle;

            int W = Ui.S(660), H = Ui.S(500);
            ClientSize = new Size(W, H);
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
            langBtn = new TitleButton();
            langBtn.Kind = TitleButtonKind.Language;
            langBtn.Bounds = new Rectangle(themeBtn.Left - Ui.S(38), Ui.S(14), Ui.S(34), Ui.S(30));
            langBtn.Click += delegate { ShowLanguageMenu(); };
            Controls.Add(langBtn);
            exitBtn = new TitleButton();
            exitBtn.Kind = TitleButtonKind.Exit;
            exitBtn.Bounds = new Rectangle(langBtn.Left - Ui.S(38), Ui.S(14), Ui.S(34), Ui.S(30));
            exitBtn.Click += delegate { app.ExitApplication(); };
            Controls.Add(exitBtn);
            langMenu = BuildLanguageMenu();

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

            newBtn = CreateButton(ButtonKind.Primary, Ui.S(16), by, Ui.S(118), bh, false);
            newBtn.Click += delegate { NewGroup(); };

            deleteBtn = CreateButton(ButtonKind.Danger, 0, by, Ui.S(58), bh, true);
            deleteBtn.Click += delegate { DeleteSelected(); };
            iconBtn = CreateButton(ButtonKind.Secondary, 0, by, Ui.S(84), bh, true);
            iconBtn.Click += delegate { IconSelected(); };
            renameBtn = CreateButton(ButtonKind.Secondary, 0, by, Ui.S(64), bh, true);
            renameBtn.Click += delegate { RenameSelected(); };
            entryBtn = CreateButton(ButtonKind.Secondary, 0, by, Ui.S(104), bh, true);
            entryBtn.Click += delegate { EntrySelected(); };
            openBtn = CreateButton(ButtonKind.Secondary, 0, by, Ui.S(84), bh, true);
            openBtn.Click += delegate { OpenSelected(); };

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
            UpdateTexts();
            if (!string.IsNullOrEmpty(selectGroupId)) list.SelectGroup(selectGroupId);
            UpdateButtons();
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
            HeaderTitle = Lang.T("app_name");
            HeaderSubtitle = Lang.T("manager_subtitle");
            Text = Lang.T("app_name");

            newBtn.Text = Lang.T("btn_new_group");
            openBtn.Text = Lang.T("btn_open_group");
            renameBtn.Text = Lang.T("btn_rename");
            iconBtn.Text = Lang.T("btn_change_icon");
            deleteBtn.Text = Lang.T("btn_delete");

            tip.SetToolTip(closeBtn, Lang.T("close"));
            tip.SetToolTip(minBtn, Lang.T("minimize"));
            tip.SetToolTip(exitBtn, Lang.T("exit_tooltip"));
            tip.SetToolTip(newBtn, Lang.T("tip_new_group"));
            tip.SetToolTip(iconBtn, Lang.T("tip_change_icon_mgr"));
            tip.SetToolTip(renameBtn, Lang.T("tip_rename"));
            tip.SetToolTip(openBtn, Lang.T("tip_open_group"));
            UpdateThemeTooltip();
            UpdateLanguageTooltip();

            miNew.Text = Lang.T("btn_new_group");
            miOpen.Text = Lang.T("menu_open_group");
            miEntry.Text = Lang.T("btn_create_entry");
            miRemoveEntry.Text = Lang.T("menu_remove_entry");
            miRename.Text = Lang.T("menu_rename");
            miIcon.Text = Lang.T("menu_change_icon");
            miDataFolder.Text = Lang.T("menu_open_data_folder");
            miDelete.Text = Lang.T("menu_delete_group");
            UpdateLanguageMenuItems();
            UpdateButtons();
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
            UpdateLanguageTooltip();
            Theme.StyleMenu(menu);
            Theme.StyleMenu(langMenu);
            InvalidateFooter();
        }

        protected override void OnLanguageChanged()
        {
            UpdateTexts();
            Theme.StyleMenu(menu);
            Theme.StyleMenu(langMenu);
            InvalidateFooter();
        }

        private ModernButton CreateButton(ButtonKind kind, int x, int y, int w, int h, bool small)
        {
            ModernButton b = new ModernButton();
            b.Kind = kind;
            b.UseSmallFont = small;
            b.Font = small ? Theme.FontButtonSmall : Theme.FontButton;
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
            miNew = MakeItem(null, delegate { NewGroup(); });
            sepA = new ToolStripSeparator();
            menu.Items.Add(sepA);
            miOpen = MakeItem("Enter", delegate { OpenSelected(); });
            miEntry = MakeItem(null, delegate { EntrySelected(); });
            miRemoveEntry = MakeItem(null, delegate { RemoveEntrySelected(); });
            sep1 = new ToolStripSeparator();
            menu.Items.Add(sep1);
            miRename = MakeItem("F2", delegate { RenameSelected(); });
            miIcon = MakeItem(null, delegate { IconSelected(); });
            sep2 = new ToolStripSeparator();
            menu.Items.Add(sep2);
            miDataFolder = MakeItem(null, delegate { ShellActions.OpenFolder(Storage.DataDir); });
            sepB = new ToolStripSeparator();
            menu.Items.Add(sepB);
            miDelete = MakeItem("Delete", delegate { DeleteSelected(); });
            menu.Opening += delegate
            {
                GroupData g = list.SelectedGroup;
                bool has = g != null;
                bool exists = has && DesktopEntryService.HasValidEntry(g);
                sepA.Visible = has;
                miOpen.Visible = has;
                miEntry.Visible = has;
                miEntry.Text = exists ? Lang.T("btn_update_entry") : Lang.T("btn_create_entry");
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
                TextRenderer.DrawText(g, Lang.T("footer_manager"), Theme.FontSmall,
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
            if (entryBtn == null) return;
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
                entryBtn.Text = exists ? Lang.T("btn_update_entry") : Lang.T("btn_create_entry");
                tip.SetToolTip(entryBtn, exists ? Lang.T("tip_entry_update_mgr") : Lang.T("tip_entry_create_mgr"));
            }
            else
            {
                entryBtn.Text = Lang.T("btn_create_entry");
                tip.SetToolTip(entryBtn, Lang.T("tip_entry_select_first"));
            }
            LayoutButtons();
        }

        private void LayoutButtons()
        {
            if (newBtn == null || deleteBtn == null) return;
            int W = ClientSize.Width;
            int by = Ui.S(406);
            int gap = Ui.S(8);

            FitButton(newBtn, 112, 30);
            newBtn.Location = new Point(Ui.S(16), by);

            for (int attempt = 0; attempt < 2; attempt++)
            {
                int x = W - Ui.S(16);
                FitButton(deleteBtn, 56, 24);
                x -= deleteBtn.Width; deleteBtn.Location = new Point(x, by); x -= gap;
                FitButton(iconBtn, 76, 24);
                x -= iconBtn.Width; iconBtn.Location = new Point(x, by); x -= gap;
                FitButton(renameBtn, 62, 24);
                x -= renameBtn.Width; renameBtn.Location = new Point(x, by); x -= gap;
                FitButton(entryBtn, 92, 24);
                x -= entryBtn.Width; entryBtn.Location = new Point(x, by); x -= gap;
                FitButton(openBtn, 70, 24);
                x -= openBtn.Width; openBtn.Location = new Point(x, by); x -= gap;
                if (x >= newBtn.Right + Ui.S(4) || gap <= Ui.S(4)) break;
                gap = Ui.S(4);
            }
        }

        private static void FitButton(ModernButton b, int minDesignWidth, int padDesign)
        {
            int textW = Theme.MeasureTextWidth(b.Text, b.Font);
            b.Width = Math.Max(Ui.S(minDesignWidth), textW + Ui.S(padDesign));
        }

        // ---------- actions ----------

        private void NewGroup()
        {
            using (InputDialog dlg = new InputDialog(Lang.T("new_group_dialog_title"),
                Lang.T("new_group_dialog_subtitle"), Lang.T("new_group_default_name"), true, true))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                GroupData created = app.CreateGroup(dlg.Value, dlg.CreateDesktopEntry);
                if (created != null)
                {
                    list.SelectGroup(created.Id);
                    SetStatus(Lang.F("status_group_created", created.Name), false);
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
                SetStatus(Lang.F(existed ? "status_entry_updated" : "status_entry_created", Path.GetFileName(path)), false);
            }
            catch (Exception ex)
            {
                SetStatus(Lang.T("status_entry_failed"), true);
                MessageBox.Show(this, Lang.F("create_entry_failed", ex.Message), Lang.T("app_name"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            UpdateButtons();
        }

        private void RemoveEntrySelected()
        {
            GroupData g = list.SelectedGroup;
            if (g == null || !DesktopEntryService.HasValidEntry(g)) return;
            DialogResult r = MessageBox.Show(this,
                Lang.F("confirm_remove_entry", g.Name),
                Lang.T("confirm_remove_entry_title"), MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (r != DialogResult.OK) return;
            app.RemoveDesktopEntry(g);
            SetStatus(Lang.F("status_entry_removed", g.Name), false);
            UpdateButtons();
        }

        private void RenameSelected()
        {
            GroupData g = list.SelectedGroup;
            if (g == null) return;
            using (InputDialog dlg = new InputDialog(Lang.T("rename_group_title"), Lang.T("rename_group_subtitle"), g.Name, false, false))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                if (dlg.Value == g.Name) return;
                app.RenameGroup(g, dlg.Value);
                list.SelectGroup(g.Id);
                SetStatus(Lang.F("status_renamed", g.Name), false);
            }
        }

        private void IconSelected()
        {
            GroupData g = list.SelectedGroup;
            if (g == null) return;
            if (app.ChooseGroupIcon(g, this))
            {
                list.Invalidate();
                SetStatus(Lang.F("status_group_icon_changed", g.Name), false);
            }
        }

        private void DeleteSelected()
        {
            GroupData g = list.SelectedGroup;
            if (g == null) return;
            DialogResult r = MessageBox.Show(this,
                Lang.F("confirm_delete_group", g.Name, g.Items.Count),
                Lang.T("confirm_delete_group_title"), MessageBoxButtons.OKCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (r != DialogResult.OK) return;
            string name = g.Name;
            app.DeleteGroup(g);
            SetStatus(Lang.F("status_group_deleted", name), false);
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
