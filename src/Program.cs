using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ShortcutBox
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            // Hidden helper used by the build script to generate the application icon.
            if (args.Length >= 2 && args[0] == "--make-assets")
            {
                try
                {
                    Directory.CreateDirectory(args[1]);
                    using (Bitmap appIcon = IconService.CreateAppIconBitmap())
                    {
                        IconService.SaveIco(appIcon, Path.Combine(args[1], "app.ico"),
                            new int[] { 16, 24, 32, 48, 64, 128, 256 });
                        appIcon.Save(Path.Combine(args[1], "app.png"), ImageFormat.Png);
                    }
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex.ToString());
                    return 1;
                }
            }

            string groupId = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--group" && i + 1 < args.Length)
                {
                    groupId = args[i + 1];
                    i++;
                }
                else if (args[i].StartsWith("--group=", StringComparison.Ordinal))
                {
                    groupId = args[i].Substring(8);
                }
            }

            string pipeName = SingleInstance.PipeName;
            bool createdNew;
            Mutex mutex = new Mutex(true, SingleInstance.MutexName, out createdNew);
            if (!createdNew)
            {
                // Hand foreground permission to the already running instance, then forward the request.
                try { NativeMethods.AllowSetForegroundWindow(-1); }
                catch { }
                string msg = !string.IsNullOrEmpty(groupId) ? "group:" + groupId : "manager";
                bool sent = SingleInstance.Send(pipeName, msg);
                if (!sent)
                {
                    MessageBox.Show(Lang.T("already_running_no_pipe"),
                        Lang.T("app_name"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                mutex.Dispose();
                return 0;
            }

            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
                {
                    try
                    {
                        MessageBox.Show(Lang.F("unhandled_error", e.Exception.Message), Lang.T("app_name"),
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    catch { }
                };

                Ui.Init();
                Lang.Set(Lang.DetectDefault());
                Storage.Init();
                string warning;
                AppData data = Storage.Load(out warning);
                Lang.Set(data.Language);
                using (ShortcutBoxContext ctx = new ShortcutBoxContext(data, pipeName, warning))
                {
                    ctx.Start(groupId);
                    Application.Run(ctx);
                }
            }
            finally
            {
                try { mutex.ReleaseMutex(); }
                catch { }
                mutex.Dispose();
            }
            return 0;
        }
    }

    internal static class SingleInstance
    {
        // Sandbox/dev runs (SHORTCUTBOX_DATA_DIR set) get their own instance namespace so they
        // never forward requests to, or collide with, a normally running ShortcutBox.
        private static string InstanceSuffix()
        {
            string dir = Environment.GetEnvironmentVariable("SHORTCUTBOX_DATA_DIR");
            if (string.IsNullOrEmpty(dir)) return "";
            unchecked
            {
                uint h = 2166136261;
                foreach (char ch in dir.ToLowerInvariant()) { h ^= ch; h *= 16777619; }
                return "." + h.ToString("x8");
            }
        }

        public static string MutexName
        {
            get { return "Local\\ShortcutBox.SingleInstance." + Process.GetCurrentProcess().SessionId + InstanceSuffix(); }
        }

        public static string PipeName
        {
            get { return "ShortcutBox_Pipe_" + Process.GetCurrentProcess().SessionId + InstanceSuffix(); }
        }

        public static bool Send(string pipeName, string message)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(message ?? "");
            for (int attempt = 0; attempt < 20; attempt++)
            {
                try
                {
                    using (NamedPipeClientStream client = new NamedPipeClientStream(".", pipeName, PipeDirection.Out))
                    {
                        client.Connect(300);
                        client.Write(bytes, 0, bytes.Length);
                        client.Flush();
                        return true;
                    }
                }
                catch
                {
                    Thread.Sleep(120);
                }
            }
            return false;
        }
    }

    public class ShortcutBoxContext : ApplicationContext
    {
        public AppData Data { get; private set; }
        private readonly string pipeName;
        private readonly string loadWarning;
        private ManagerWindow manager;
        private readonly Dictionary<string, GroupWindow> groupWindows = new Dictionary<string, GroupWindow>();
        private Control invoker;
        private volatile bool pipeStop = false;
        private bool exiting = false;
        private int cascade = 0;

        public ShortcutBoxContext(AppData data, string pipeName, string loadWarning)
        {
            Data = data;
            this.pipeName = pipeName;
            this.loadWarning = loadWarning;
            invoker = new Control();
            invoker.CreateControl();
        }

        public void Start(string groupId)
        {
            Lang.Set(Data.Language);
            Theme.SetLanguageFont(Lang.FontFamilyName);
            Theme.SetDark(Data.DarkMode);
            GroupWindow w = null;
            if (!string.IsNullOrEmpty(groupId)) w = OpenGroupInternal(groupId);
            if (w == null) ShowManagerInternal(null);
            StartPipeServer();

            if (!string.IsNullOrEmpty(loadWarning))
            {
                string warning = loadWarning;
                invoker.BeginInvoke(new Action(delegate
                {
                    try
                    {
                        MessageBox.Show(CurrentOwner(), Lang.F("storage_corrupt_warning", warning), Lang.T("app_name"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    catch { }
                }));
            }
        }

        // ---------- single instance pipe ----------

        private void StartPipeServer()
        {
            Thread t = new Thread(PipeLoop);
            t.IsBackground = true;
            t.Name = "ShortcutBoxPipe";
            t.Start();
        }

        private void PipeLoop()
        {
            while (!pipeStop)
            {
                try
                {
                    using (NamedPipeServerStream server = new NamedPipeServerStream(
                        pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.None))
                    {
                        server.WaitForConnection();
                        string msg = "";
                        using (StreamReader reader = new StreamReader(server, Encoding.UTF8))
                            msg = reader.ReadToEnd();
                        string m = (msg ?? "").Trim();
                        if (m.Length > 0 && invoker != null && !invoker.IsDisposed)
                        {
                            try
                            {
                                invoker.BeginInvoke(new Action(delegate { ProcessExternalRequest(m); }));
                            }
                            catch { }
                        }
                    }
                }
                catch
                {
                    if (!pipeStop) Thread.Sleep(80);
                }
            }
        }

        private void ProcessExternalRequest(string msg)
        {
            if (msg.StartsWith("group:", StringComparison.Ordinal))
            {
                string id = msg.Substring(6).Trim();
                GroupWindow w = OpenGroupInternal(id);
                if (w == null) ShowManagerInternal(null);
            }
            else if (msg.StartsWith("manager:", StringComparison.Ordinal))
            {
                ShowManagerInternal(msg.Substring(8).Trim());
            }
            else
            {
                ShowManagerInternal(null);
            }
        }

        // ---------- windows ----------

        public void ShowManager(string selectGroupId)
        {
            ShowManagerInternal(selectGroupId);
        }

        private void ShowManagerInternal(string selectGroupId)
        {
            if (manager != null && !manager.IsDisposed)
            {
                if (!string.IsNullOrEmpty(selectGroupId)) manager.SelectGroup(selectGroupId);
                ActivateWindow(manager);
                return;
            }
            manager = new ManagerWindow(this, selectGroupId);
            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            int x = wa.X + (wa.Width - manager.Width) / 2;
            int y = wa.Y + (wa.Height - manager.Height) / 2 - Ui.S(16);
            y = Math.Max(wa.Y, y);
            manager.Location = new Point(x, y);
            manager.Show();
            ActivateWindow(manager);
        }

        public void OpenGroup(string id)
        {
            if (OpenGroupInternal(id) == null) ShowManagerInternal(null);
        }

        private GroupWindow OpenGroupInternal(string id)
        {
            GroupData g = FindGroup(id);
            if (g == null) return null;
            GroupWindow w;
            if (groupWindows.TryGetValue(id, out w))
            {
                if (w != null && !w.IsDisposed)
                {
                    ActivateWindow(w);
                    return w;
                }
                groupWindows.Remove(id);
            }
            w = new GroupWindow(this, g);
            groupWindows[id] = w;
            PositionCascade(w);
            w.Show();
            ActivateWindow(w);
            return w;
        }

        private void PositionCascade(Form f)
        {
            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            int off = Ui.S(26) * (cascade % 7);
            cascade++;
            int x = wa.X + (wa.Width - f.Width) / 2 + off - Ui.S(52);
            int y = wa.Y + (wa.Height - f.Height) / 2 + off - Ui.S(36);
            x = Math.Max(wa.X, Math.Min(x, wa.Right - f.Width));
            y = Math.Max(wa.Y, Math.Min(y, wa.Bottom - f.Height));
            f.Location = new Point(x, y);
        }

        private void ActivateWindow(Form f)
        {
            if (f == null || f.IsDisposed) return;
            if (f.WindowState == FormWindowState.Minimized) f.WindowState = FormWindowState.Normal;
            if (!f.Visible) f.Show();
            f.Activate();
            f.BringToFront();
            try { NativeMethods.SetForegroundWindow(f.Handle); }
            catch { }
        }

        public void OnGroupWindowClosed(GroupWindow w, string groupId)
        {
            GroupWindow cur;
            if (groupWindows.TryGetValue(groupId, out cur) && ReferenceEquals(cur, w))
                groupWindows.Remove(groupId);
            CheckExit();
        }

        public void OnManagerWindowClosed(ManagerWindow w)
        {
            if (ReferenceEquals(manager, w)) manager = null;
            CheckExit();
        }

        // Invoked by the power button in any window: close everything and terminate the process.
        public void ExitApplication()
        {
            if (exiting) return;
            exiting = true;
            pipeStop = true;
            if (manager != null && !manager.IsDisposed)
            {
                try { manager.Close(); }
                catch { }
            }
            List<GroupWindow> wins = new List<GroupWindow>(groupWindows.Values);
            foreach (GroupWindow w in wins)
            {
                if (w != null && !w.IsDisposed)
                {
                    try { w.Close(); }
                    catch { }
                }
            }
            try { ExitThread(); }
            catch { }
        }

        private void CheckExit()
        {
            if (exiting) return;
            if (manager == null && groupWindows.Count == 0)
            {
                exiting = true;
                ExitThread();
            }
        }

        private IWin32Window CurrentOwner()
        {
            Form active = Form.ActiveForm;
            if (active != null && !active.IsDisposed) return active;
            if (manager != null && !manager.IsDisposed) return manager;
            foreach (GroupWindow w in groupWindows.Values)
                if (w != null && !w.IsDisposed) return w;
            return null;
        }

        private GroupData FindGroup(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (GroupData g in Data.Groups)
                if (g != null && g.Id == id) return g;
            return null;
        }

        // ---------- data mutations ----------

        public bool Save()
        {
            string err;
            if (Storage.Save(Data, out err)) return true;
            try
            {
                MessageBox.Show(CurrentOwner(), Lang.F("save_failed", err), Lang.T("app_name"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { }
            return false;
        }

        public void SetLanguage(string code)
        {
            string c = Lang.NormalizeCode(code);
            if (c == Lang.Current) return;
            Data.Language = c;
            Lang.Set(c);
            Theme.SetLanguageFont(Lang.FontFamilyName);
            Save();
            RefreshAllLanguages();
        }

        private void RefreshAllLanguages()
        {
            if (manager != null && !manager.IsDisposed) manager.RefreshLanguage();
            foreach (GroupWindow w in groupWindows.Values)
                if (w != null && !w.IsDisposed) w.RefreshLanguage();
        }

        public void ToggleDarkMode()
        {
            Data.DarkMode = !Data.DarkMode;
            Theme.SetDark(Data.DarkMode);
            Save();
            RefreshAllThemes();
        }

        private void RefreshAllThemes()
        {
            if (manager != null && !manager.IsDisposed) manager.RefreshTheme();
            foreach (GroupWindow w in groupWindows.Values)
                if (w != null && !w.IsDisposed) w.RefreshTheme();
        }

        public GroupData CreateGroup(string name, bool createDesktopEntry)
        {
            GroupData g = new GroupData();
            g.Id = IdGen.NewId();
            g.Name = (name ?? "").Trim();
            if (g.Name.Length == 0) g.Name = Lang.T("new_group_default_name");
            g.IconFile = "group_" + g.Id + ".png";
            Data.Groups.Add(g);
            try { IconService.ResetDefaultGroupIcon(g); }
            catch { }
            Save();
            if (createDesktopEntry)
            {
                try
                {
                    DesktopEntryService.CreateOrUpdate(g);
                    Save();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(CurrentOwner(), Lang.F("create_entry_failed", ex.Message), Lang.T("app_name"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            NotifyGroupsChanged();
            OpenGroupInternal(g.Id);
            return g;
        }

        public void RenameGroup(GroupData g, string newName)
        {
            if (g == null) return;
            string n = (newName ?? "").Trim();
            if (n.Length == 0 || n == g.Name) return;
            g.Name = n;
            try { DesktopEntryService.UpdateAfterRename(g); }
            catch { }
            Save();
            NotifyGroupChanged(g);
        }

        public void DeleteGroup(GroupData g)
        {
            if (g == null) return;
            GroupWindow w;
            if (groupWindows.TryGetValue(g.Id, out w) && w != null && !w.IsDisposed) w.Close();
            DesktopEntryService.Remove(g);
            foreach (ShortcutItem it in g.Items) IconService.DeleteItemIcon(it);
            IconService.DeleteGroupIcons(g);
            Data.Groups.Remove(g);
            Save();
            NotifyGroupsChanged();
        }

        public string CreateOrUpdateDesktopEntry(GroupData g)
        {
            string path = DesktopEntryService.CreateOrUpdate(g);
            Save();
            NotifyGroupChanged(g);
            return path;
        }

        public void RemoveDesktopEntry(GroupData g)
        {
            if (g == null) return;
            DesktopEntryService.Remove(g);
            Save();
            NotifyGroupChanged(g);
        }

        public void NotifyGroupChanged(GroupData g)
        {
            if (g == null) return;
            if (manager != null && !manager.IsDisposed) manager.RefreshData();
            GroupWindow w;
            if (groupWindows.TryGetValue(g.Id, out w) && w != null && !w.IsDisposed) w.OnGroupUpdated();
        }

        private void NotifyGroupsChanged()
        {
            if (manager != null && !manager.IsDisposed) manager.RefreshData();
        }

        // ---------- icons ----------

        private static string SafeExt(string path)
        {
            try { return Path.GetExtension(path).ToLowerInvariant(); }
            catch { return ""; }
        }

        private static bool IsIconContainerExt(string path)
        {
            string ext = SafeExt(path);
            return ext == ".exe" || ext == ".dll" || ext == ".ico" || ext == ".cpl";
        }

        private static string SystemShell32()
        {
            try
            {
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "shell32.dll");
                if (File.Exists(p)) return p;
            }
            catch { }
            return "shell32.dll";
        }

        private static string PickImageFile(IWin32Window owner)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = Lang.T("pick_image_title");
                dlg.CheckFileExists = true;
                dlg.Filter = Lang.T("pick_image_filter");
                if (dlg.ShowDialog(owner) == DialogResult.OK) return dlg.FileName;
            }
            return null;
        }

        private static bool PickIcon(IWin32Window owner, string initialPath, int initialIndex,
            out string chosenPath, out int chosenIndex)
        {
            chosenPath = null;
            chosenIndex = 0;
            StringBuilder sb = new StringBuilder(1024);
            if (!string.IsNullOrEmpty(initialPath)) sb.Append(initialPath);
            int idx = initialIndex < 0 ? 0 : initialIndex;
            int ok = 0;
            try
            {
                ok = NativeMethods.PickIconDlg(owner != null ? owner.Handle : IntPtr.Zero, sb, sb.Capacity, ref idx);
            }
            catch { ok = 0; }
            if (ok == 0) return false;
            string chosen = sb.ToString().Trim().Trim('"');
            if (chosen.Length == 0) return false;
            chosenPath = chosen;
            chosenIndex = idx;
            return true;
        }

        public bool ChooseGroupIcon(GroupData g, IWin32Window owner)
        {
            if (g == null) return false;
            IconPickAction action = IconPickAction.Cancel;
            using (IconPickerDialog dlg = new IconPickerDialog(g.Name, true))
            {
                if (dlg.ShowDialog(owner) != DialogResult.OK) return false;
                action = dlg.Action;
            }
            try
            {
                if (action == IconPickAction.Reset)
                {
                    IconService.ResetDefaultGroupIcon(g);
                }
                else if (action == IconPickAction.FromImage)
                {
                    string file = PickImageFile(owner);
                    if (file == null) return false;
                    string ext = SafeExt(file);
                    if (ext == ".exe" || ext == ".dll") IconService.ApplyGroupExtracted(g, file, 0);
                    else IconService.ApplyGroupImage(g, file);
                }
                else if (action == IconPickAction.FromProgram)
                {
                    string initial = "";
                    if (!string.IsNullOrEmpty(g.IconSource) && File.Exists(g.IconSource)) initial = g.IconSource;
                    if (initial.Length == 0) initial = SystemShell32();
                    string src;
                    int idx;
                    if (!PickIcon(owner, initial, g.IconIndex, out src, out idx)) return false;
                    IconService.ApplyGroupExtracted(g, src, idx);
                }
                else return false;

                if (DesktopEntryService.HasValidEntry(g)) DesktopEntryService.Refresh(g);
                Save();
                NotifyGroupChanged(g);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner, Lang.F("change_icon_failed", ex.Message), Lang.T("app_name"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        public bool ChooseItemIcon(ShortcutItem item, IWin32Window owner)
        {
            if (item == null) return false;
            bool hasCustom = !string.IsNullOrEmpty(item.IconFile);
            IconPickAction action = IconPickAction.Cancel;
            using (IconPickerDialog dlg = new IconPickerDialog(item.Name, hasCustom))
            {
                if (dlg.ShowDialog(owner) != DialogResult.OK) return false;
                action = dlg.Action;
            }
            try
            {
                if (action == IconPickAction.Reset)
                {
                    IconService.ResetItemIcon(item);
                }
                else if (action == IconPickAction.FromImage)
                {
                    string file = PickImageFile(owner);
                    if (file == null) return false;
                    string ext = SafeExt(file);
                    if (ext == ".exe" || ext == ".dll") IconService.ApplyItemExtracted(item, file, 0);
                    else IconService.ApplyItemImage(item, file);
                }
                else if (action == IconPickAction.FromProgram)
                {
                    string initial = "";
                    if (!string.IsNullOrEmpty(item.IconSource) && File.Exists(item.IconSource)) initial = item.IconSource;
                    else if (!string.IsNullOrEmpty(item.Target) && File.Exists(item.Target) && IsIconContainerExt(item.Target)) initial = item.Target;
                    if (initial.Length == 0) initial = SystemShell32();
                    string src;
                    int idx;
                    if (!PickIcon(owner, initial, item.IconIndex, out src, out idx)) return false;
                    IconService.ApplyItemExtracted(item, src, idx);
                }
                else return false;

                Save();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner, Lang.F("change_icon_failed", ex.Message), Lang.T("app_name"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                pipeStop = true;
                try { if (invoker != null && !invoker.IsDisposed) invoker.Dispose(); }
                catch { }
            }
            base.Dispose(disposing);
        }
    }
}
