using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace ShortcutBox
{
    public class ResolvedShortcut
    {
        public string Target = "";
        public string Arguments = "";
        public string WorkingDirectory = "";
        public string IconPath = "";
        public int IconIndex = 0;
        public string Description = "";
    }

    public static class ShortcutResolver
    {
        public static ResolvedShortcut Resolve(string lnkPath)
        {
            ResolvedShortcut r = new ResolvedShortcut();
            object shell = null;
            object sc = null;
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return r;
                shell = Activator.CreateInstance(t);
                sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                r.Target = Environment.ExpandEnvironmentVariables(SafeGet(sc, "TargetPath")).Trim();
                r.Arguments = SafeGet(sc, "Arguments");
                r.WorkingDirectory = Environment.ExpandEnvironmentVariables(SafeGet(sc, "WorkingDirectory")).Trim();
                r.Description = SafeGet(sc, "Description");
                string iconLoc = SafeGet(sc, "IconLocation");
                ParseIconLocation(iconLoc, out r.IconPath, out r.IconIndex);
            }
            catch
            {
            }
            finally
            {
                ReleaseCom(sc);
                ReleaseCom(shell);
            }
            return r;
        }

        public static void SaveShortcut(string lnkPath, string targetPath, string arguments,
            string workingDirectory, string iconLocation, string description)
        {
            object shell = null;
            object sc = null;
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) throw new InvalidOperationException(Lang.T("wscript_missing"));
                shell = Activator.CreateInstance(t);
                sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                SafeSet(sc, "TargetPath", targetPath ?? "");
                SafeSet(sc, "Arguments", arguments ?? "");
                SafeSet(sc, "WorkingDirectory", workingDirectory ?? "");
                SafeSet(sc, "Description", description ?? "");
                SafeSet(sc, "IconLocation", iconLocation ?? "");
                t.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
            }
            finally
            {
                ReleaseCom(sc);
                ReleaseCom(shell);
            }
        }

        public static void ParseIconLocation(string loc, out string path, out int index)
        {
            path = "";
            index = 0;
            if (string.IsNullOrEmpty(loc)) return;
            string s = loc.Trim();
            int comma = s.LastIndexOf(',');
            if (comma >= 0)
            {
                string idxPart = s.Substring(comma + 1).Trim();
                int idx;
                if (int.TryParse(idxPart, out idx))
                {
                    string p = comma > 0 ? s.Substring(0, comma).Trim().Trim('"') : "";
                    path = p.Length > 0 ? Environment.ExpandEnvironmentVariables(p) : "";
                    index = idx;
                    return;
                }
            }
            path = Environment.ExpandEnvironmentVariables(s.Trim('"'));
        }

        private static string SafeGet(object com, string name)
        {
            try
            {
                object v = com.GetType().InvokeMember(name, BindingFlags.GetProperty, null, com, null);
                return v == null ? "" : Convert.ToString(v);
            }
            catch
            {
                return "";
            }
        }

        private static void SafeSet(object com, string name, object value)
        {
            try
            {
                com.GetType().InvokeMember(name, BindingFlags.SetProperty, null, com, new object[] { value });
            }
            catch
            {
            }
        }

        private static void ReleaseCom(object o)
        {
            if (o != null && Marshal.IsComObject(o))
            {
                try { Marshal.FinalReleaseComObject(o); }
                catch { }
            }
        }
    }

    public static class ShortcutImporter
    {
        public static ShortcutItem FromPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            string full;
            try { full = Path.GetFullPath(path); }
            catch { full = path; }
            bool isFile = false;
            bool isDir = false;
            try { isFile = File.Exists(full); isDir = Directory.Exists(full); }
            catch { }
            if (!isFile && !isDir) return null;

            ShortcutItem item = new ShortcutItem();
            item.Id = IdGen.NewId();
            string ext = isFile ? Path.GetExtension(full).ToLowerInvariant() : "";

            if (ext == ".lnk")
            {
                ResolvedShortcut r = ShortcutResolver.Resolve(full);
                string lnkName = Path.GetFileNameWithoutExtension(full);
                item.Name = string.IsNullOrWhiteSpace(lnkName) ? Lang.T("default_shortcut_name") : lnkName;
                item.SourcePath = full;
                if (!string.IsNullOrWhiteSpace(r.Target))
                {
                    item.Target = r.Target;
                    item.Arguments = r.Arguments ?? "";
                    item.WorkingDirectory = r.WorkingDirectory ?? "";
                    if (item.WorkingDirectory.Length == 0)
                    {
                        try
                        {
                            if (File.Exists(item.Target))
                                item.WorkingDirectory = Path.GetDirectoryName(item.Target) ?? "";
                        }
                        catch { }
                    }
                    if (!string.IsNullOrEmpty(r.IconPath))
                    {
                        item.IconSource = r.IconPath;
                        item.IconIndex = r.IconIndex;
                    }
                }
                else
                {
                    // Unresolved shortcut (e.g. some Store apps): let the shell launch the .lnk itself.
                    item.Target = full;
                }
                return item;
            }

            if (isDir)
            {
                item.Target = full;
                string trimmed = full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string folderName = "";
                try { folderName = Path.GetFileName(trimmed); }
                catch { }
                item.Name = string.IsNullOrEmpty(folderName) ? full : folderName;
                return item;
            }

            item.Target = full;
            string fileName = Path.GetFileNameWithoutExtension(full);
            if (string.IsNullOrEmpty(fileName)) fileName = Path.GetFileName(full);
            item.Name = string.IsNullOrEmpty(fileName) ? Lang.T("default_shortcut_name") : fileName;
            try { item.WorkingDirectory = Path.GetDirectoryName(full) ?? ""; }
            catch { }
            return item;
        }
    }
}
