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
                MessageBox.Show(owner, "这个快捷方式没有可用的启动路径。", "无法打开",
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
                    MessageBox.Show(owner, "找不到目标程序：\n" + target +
                        "\n\n它可能已被卸载或移动。\n可以移除这个快捷方式后重新添加。", "无法打开",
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
                MessageBox.Show(owner, "无法打开「" + item.Name + "」。\n\n" + ex.Message, "无法打开",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner, "无法打开「" + item.Name + "」。\n\n" + ex.Message, "无法打开",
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
                MessageBox.Show(owner, "这个快捷方式指向系统应用或商店应用，没有可查看的安装目录。", "安装目录",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            string dir = GetInstallDirectory(item);
            if (dir.Length == 0)
            {
                MessageBox.Show(owner, "没有找到这个快捷方式的安装目录。\n\n目标：" + (item.Target ?? ""), "安装目录",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            if (!Directory.Exists(dir))
            {
                MessageBox.Show(owner, "安装目录不存在：\n" + dir + "\n\n软件可能已被卸载或移动。", "安装目录",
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
                MessageBox.Show(owner, "无法打开安装目录：\n" + ex.Message, "安装目录",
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
