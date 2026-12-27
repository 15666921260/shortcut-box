using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace ShortcutBox
{
    public static class ShellActions
    {
        public static bool IsPathLike(string target)
        {
            if (string.IsNullOrWhiteSpace(target)) return false;
            string t = target.Trim();
            if (t.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)) return false;
            if (t.StartsWith("::")) return false;
            int scheme = t.IndexOf("://", StringComparison.Ordinal);
            if (scheme > 0 && scheme < 12) return false;
            try { return Path.IsPathRooted(t); }
            catch { return false; }
        }

        public static bool TargetExists(ShortcutItem item)
        {
            if (item == null) return false;
            string t = item.Target;
            if (!IsPathLike(t)) return true;
            try { return File.Exists(t) || Directory.Exists(t); }
            catch { return false; }
        }

        public static string GetInstallDirectory(ShortcutItem item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.Target)) return "";
            if (!IsPathLike(item.Target)) return "";
            string t = item.Target.Trim().Trim('"');
            if (!string.IsNullOrEmpty(item.Arguments) &&
                item.Arguments.IndexOf("shell:", StringComparison.OrdinalIgnoreCase) >= 0)
                return "";
            string ext = "";
            try { ext = Path.GetExtension(t).ToLowerInvariant(); }
            catch { }
            if (ext == ".lnk" || ext == ".url") return "";
            try
            {
                if (Directory.Exists(t)) return t;
                return Path.GetDirectoryName(t) ?? "";
            }
            catch { return ""; }
        }

        public static bool TryLaunch(ShortcutItem item, bool asAdmin, IWin32Window owner)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.Target))
            {
                MessageBox.Show(owner, Lang.T("launch_no_path"), Lang.T("msg_cannot_open"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            string target = item.Target;
            if (IsPathLike(target))
            {
                bool exists = false;
                try { exists = File.Exists(target) || Directory.Exists(target); }
                catch { }
                if (!exists)
                {
                    MessageBox.Show(owner, Lang.F("target_missing", target), Lang.T("msg_cannot_open"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = target;
                psi.Arguments = item.Arguments ?? "";
                string wd = item.WorkingDirectory ?? "";
                if (wd.Length > 0 && Directory.Exists(wd))
                {
                    psi.WorkingDirectory = wd;
                }
                else if (File.Exists(target))
                {
                    try { psi.WorkingDirectory = Path.GetDirectoryName(target) ?? ""; }
                    catch { }
                }
                psi.UseShellExecute = true;
                if (asAdmin) psi.Verb = "runas";
                Process.Start(psi);
                return true;
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223) return false; // UAC cancelled by user
                MessageBox.Show(owner, Lang.F("cannot_open_item", item.Name, ex.Message), Lang.T("msg_cannot_open"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner, Lang.F("cannot_open_item", item.Name, ex.Message), Lang.T("msg_cannot_open"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        public static bool OpenInstallDirectory(ShortcutItem item, IWin32Window owner)
        {
            if (item == null) return false;
            if (!string.IsNullOrEmpty(item.Arguments) &&
                item.Arguments.IndexOf("shell:", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                MessageBox.Show(owner, Lang.T("store_app_no_install_dir"), Lang.T("msg_install_dir"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            string dir = GetInstallDirectory(item);
            if (dir.Length == 0)
            {
                MessageBox.Show(owner, Lang.F("no_install_dir_found", item.Target ?? ""), Lang.T("msg_install_dir"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            if (!Directory.Exists(dir))
            {
                MessageBox.Show(owner, Lang.F("install_dir_missing", dir), Lang.T("msg_install_dir"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            try
            {
                string target = item.Target ?? "";
                if (File.Exists(target))
                    Process.Start("explorer.exe", "/select,\"" + target + "\"");
                else
                    Process.Start("explorer.exe", "\"" + dir + "\"");
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner, Lang.F("cannot_open_install_dir", ex.Message), Lang.T("msg_install_dir"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        public static void OpenFolder(string dir)
        {
            try
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            catch { }
        }
    }
}
