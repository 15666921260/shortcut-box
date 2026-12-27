using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ShortcutBox
{
    public static class DesktopEntryService
    {
        public static string GetDesktopDir()
        {
            string env = Environment.GetEnvironmentVariable("SHORTCUTBOX_DESKTOP_DIR");
            if (!string.IsNullOrEmpty(env))
            {
                try { Directory.CreateDirectory(env); }
                catch { }
                return env;
            }
            return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        }

        public static bool HasValidEntry(GroupData g)
        {
            if (g == null || string.IsNullOrEmpty(g.DesktopShortcut)) return false;
            try { return File.Exists(g.DesktopShortcut); }
            catch { return false; }
        }

        public static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) name = Lang.T("default_group_name");
            string invalid = new string(Path.GetInvalidFileNameChars());
            StringBuilder sb = new StringBuilder();
            foreach (char c in name.Trim())
            {
                if (invalid.IndexOf(c) >= 0 || c < 32) sb.Append('_');
                else sb.Append(c);
            }
            string s = sb.ToString().Trim().TrimEnd('.');
            if (s.Length == 0) s = Lang.T("default_group_name");
            if (s.Length > 60) s = s.Substring(0, 60).Trim();
            if (s.Length == 0) s = Lang.T("default_group_name");
            return s;
        }

        private static string UniquePath(string dir, string baseName)
        {
            string p = Path.Combine(dir, baseName + ".lnk");
            int i = 2;
            while (File.Exists(p))
            {
                p = Path.Combine(dir, baseName + " (" + i + ").lnk");
                i++;
            }
            return p;
        }

        public static string CreateOrUpdate(GroupData g)
        {
            if (g == null) throw new ArgumentNullException("g");
            string ico = IconService.EnsureGroupIconFiles(g);
            string dir = GetDesktopDir();
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string path;
            if (!string.IsNullOrEmpty(g.DesktopShortcut) && File.Exists(g.DesktopShortcut))
            {
                path = g.DesktopShortcut;
            }
            else
            {
                path = UniquePath(dir, SanitizeFileName(g.Name));
            }
            string exe = Application.ExecutablePath;
            ShortcutResolver.SaveShortcut(path, exe, "--group " + g.Id,
                Path.GetDirectoryName(exe) ?? "", ico + ",0", Lang.T("app_name") + " - " + g.Name);
            g.DesktopShortcut = path;
            NotifyShell();
            return path;
        }

        // Re-writes the shortcut in place (same path) to refresh its icon / description.
        public static void Refresh(GroupData g)
        {
            if (g == null) return;
            if (!HasValidEntry(g))
            {
                g.DesktopShortcut = "";
                return;
            }
            try { CreateOrUpdate(g); }
            catch { }
        }

        // Called after g.Name has been changed. Renames the desktop .lnk if it exists.
        public static void UpdateAfterRename(GroupData g)
        {
            if (g == null || string.IsNullOrEmpty(g.DesktopShortcut)) return;
            string oldPath = g.DesktopShortcut;
            bool oldExists = false;
            try { oldExists = File.Exists(oldPath); }
            catch { }
            if (!oldExists)
            {
                g.DesktopShortcut = "";
                return;
            }
            string dir = "";
            try { dir = Path.GetDirectoryName(oldPath) ?? ""; }
            catch { }
            if (dir.Length == 0) dir = GetDesktopDir();
            string newPath = Path.Combine(dir, SanitizeFileName(g.Name) + ".lnk");
            if (!string.Equals(oldPath, newPath, StringComparison.OrdinalIgnoreCase))
            {
                if (File.Exists(newPath)) newPath = UniquePath(dir, SanitizeFileName(g.Name));
            }
            if (oldPath != newPath)
            {
                try
                {
                    File.Move(oldPath, newPath);
                    g.DesktopShortcut = newPath;
                }
                catch
                {
                    g.DesktopShortcut = oldPath;
                }
            }
            try { CreateOrUpdate(g); }
            catch { NotifyShell(); }
        }

        public static void Remove(GroupData g)
        {
            if (g == null) return;
            if (!string.IsNullOrEmpty(g.DesktopShortcut))
            {
                try { if (File.Exists(g.DesktopShortcut)) File.Delete(g.DesktopShortcut); }
                catch { }
                g.DesktopShortcut = "";
                NotifyShell();
            }
        }

        public static void NotifyShell()
        {
            try { NativeMethods.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); }
            catch { }
        }
    }
}
