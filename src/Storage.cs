using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace ShortcutBox
{
    public static class Storage
    {
        public static string DataDir { get; private set; }
        public static string IconsDir { get; private set; }
        public static string DataFile { get; private set; }

        public static void Init()
        {
            string env = Environment.GetEnvironmentVariable("SHORTCUTBOX_DATA_DIR");
            if (!string.IsNullOrEmpty(env))
                DataDir = env;
            else
                DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ShortcutBox");
            IconsDir = Path.Combine(DataDir, "icons");
            DataFile = Path.Combine(DataDir, "data.json");
            try
            {
                Directory.CreateDirectory(DataDir);
                Directory.CreateDirectory(IconsDir);
            }
            catch { }
        }

        public static AppData Load(out string warning)
        {
            warning = null;
            AppData data = null;
            if (File.Exists(DataFile))
            {
                try
                {
                    string json = File.ReadAllText(DataFile, Encoding.UTF8);
                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        JavaScriptSerializer js = new JavaScriptSerializer();
                        js.MaxJsonLength = int.MaxValue;
                        data = js.Deserialize<AppData>(json);
                    }
                }
                catch (Exception ex)
                {
                    warning = ex.Message;
                    try
                    {
                        string bak = DataFile + ".corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                        File.Copy(DataFile, bak, true);
                    }
                    catch { }
                    data = null;
                }
            }
            if (data == null) data = new AppData();
            Normalize(data);
            return data;
        }

        public static void Normalize(AppData data)
        {
            if (string.IsNullOrEmpty(data.Language)) data.Language = Lang.DetectDefault();
            data.Language = Lang.NormalizeCode(data.Language);
            if (data.Groups == null) data.Groups = new List<GroupData>();
            for (int gi = data.Groups.Count - 1; gi >= 0; gi--)
            {
                GroupData g = data.Groups[gi];
                if (g == null) { data.Groups.RemoveAt(gi); continue; }
                if (string.IsNullOrEmpty(g.Id)) g.Id = IdGen.NewId();
                if (g.Name == null) g.Name = Lang.T("unnamed_group");
                if (g.IconFile == null) g.IconFile = "";
                if (string.IsNullOrEmpty(g.IconFile)) g.IconFile = "group_" + g.Id + ".png";
                if (g.IconSource == null) g.IconSource = "";
                if (g.DesktopShortcut == null) g.DesktopShortcut = "";
                if (g.WindowWidth < 0) g.WindowWidth = 0;
                if (g.WindowHeight < 0) g.WindowHeight = 0;
                if (g.Items == null) g.Items = new List<ShortcutItem>();
                for (int ii = g.Items.Count - 1; ii >= 0; ii--)
                {
                    ShortcutItem it = g.Items[ii];
                    if (it == null) { g.Items.RemoveAt(ii); continue; }
                    if (string.IsNullOrEmpty(it.Id)) it.Id = IdGen.NewId();
                    if (it.Name == null) it.Name = Lang.T("default_shortcut_name");
                    if (it.Target == null) it.Target = "";
                    if (it.Arguments == null) it.Arguments = "";
                    if (it.WorkingDirectory == null) it.WorkingDirectory = "";
                    if (it.SourcePath == null) it.SourcePath = "";
                    if (it.IconFile == null) it.IconFile = "";
                    if (it.IconSource == null) it.IconSource = "";
                    if (it.Name.Length == 0) it.Name = Lang.T("default_shortcut_name");
                }
                NormalizeSlots(g.Items);
            }
        }

        // Grid positions are fixed cells: assign every shortcut a unique, non-negative slot.
        // Existing valid slots are kept (so intentional gaps survive); items without one fill the gaps
        // in list order. Old data.json files (no Slot field) therefore migrate to 0..n-1 in order.
        public static void NormalizeSlots(List<ShortcutItem> items)
        {
            if (items == null) return;
            HashSet<int> used = new HashSet<int>();
            for (int i = 0; i < items.Count; i++)
            {
                ShortcutItem it = items[i];
                if (it == null) continue;
                if (it.Slot < 0 || used.Contains(it.Slot)) it.Slot = -1;
                else used.Add(it.Slot);
            }
            int next = 0;
            for (int i = 0; i < items.Count; i++)
            {
                ShortcutItem it = items[i];
                if (it == null || it.Slot >= 0) continue;
                while (used.Contains(next)) next++;
                it.Slot = next;
                used.Add(next);
            }
        }

        public static int NextFreeSlot(List<ShortcutItem> items)
        {
            HashSet<int> used = new HashSet<int>();
            if (items != null)
            {
                foreach (ShortcutItem it in items)
                    if (it != null && it.Slot >= 0) used.Add(it.Slot);
            }
            int s = 0;
            while (used.Contains(s)) s++;
            return s;
        }

        public static bool Save(AppData data, out string error)
        {
            error = null;
            try
            {
                Directory.CreateDirectory(DataDir);
                JavaScriptSerializer js = new JavaScriptSerializer();
                js.MaxJsonLength = int.MaxValue;
                string json = js.Serialize(data);
                string tmp = DataFile + ".tmp";
                File.WriteAllText(tmp, json, new UTF8Encoding(false));
                if (File.Exists(DataFile))
                {
                    try
                    {
                        File.Replace(tmp, DataFile, null);
                    }
                    catch
                    {
                        File.Copy(tmp, DataFile, true);
                        File.Delete(tmp);
                    }
                }
                else
                {
                    File.Move(tmp, DataFile);
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static string GetIconPath(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return "";
            return Path.Combine(IconsDir, fileName);
        }
    }
}
