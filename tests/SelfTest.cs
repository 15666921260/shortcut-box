using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using ShortcutBox;

namespace ShortcutBoxTests
{
    internal static class SelfTest
    {
        private static int passed = 0;
        private static int failed = 0;

        private static void Check(bool condition, string name)
        {
            if (condition) { passed++; Console.WriteLine("PASS  " + name); }
            else { failed++; Console.WriteLine("FAIL  " + name); }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            string sandbox = args.Length > 0 ? Path.GetFullPath(args[0]) : Path.Combine(Path.GetTempPath(), "ShortcutBoxSelfTest-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            string dataDir = Path.Combine(sandbox, "data");
            string desktopDir = Path.Combine(sandbox, "desktop");
            Directory.CreateDirectory(dataDir);
            Directory.CreateDirectory(desktopDir);
            Environment.SetEnvironmentVariable("SHORTCUTBOX_DATA_DIR", dataDir);
            Environment.SetEnvironmentVariable("SHORTCUTBOX_DESKTOP_DIR", desktopDir);
            Console.WriteLine("Sandbox: " + sandbox);

            try
            {
                Run(sandbox, dataDir, desktopDir);
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("FAIL  unhandled exception: " + ex);
            }
            Console.WriteLine();
            Console.WriteLine("Result: " + passed + " passed, " + failed + " failed");
            return failed == 0 ? 0 : 1;
        }

        private static Bitmap MakeTestImage(int w, int h)
        {
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.Orange, Color.Crimson, 30f))
                    g.FillRectangle(br, 0, 0, w, h);
                using (SolidBrush b = new SolidBrush(Color.White))
                    g.FillEllipse(b, w / 2 - 80, h / 2 - 80, 160, 160);
            }
            return bmp;
        }

        private static void Run(string sandbox, string dataDir, string desktopDir)
        {
            string comspec = Environment.GetEnvironmentVariable("ComSpec");
            if (string.IsNullOrEmpty(comspec)) comspec = @"C:\Windows\System32\cmd.exe";
            Check(File.Exists(comspec), "ComSpec exists: " + comspec);

            // ---------- storage ----------
            Storage.Init();
            string warning;
            AppData data = Storage.Load(out warning);
            Check(data != null && data.Groups.Count == 0 && warning == null, "Load empty data");

            // ---------- .lnk create / resolve / import ----------
            string lnkPath = Path.Combine(sandbox, "Test Tool.lnk");
            ShortcutResolver.SaveShortcut(lnkPath, comspec, "/c echo hi", sandbox, comspec + ",0", "Test shortcut");
            Check(File.Exists(lnkPath), "Create .lnk with WScript.Shell");

            ResolvedShortcut resolved = ShortcutResolver.Resolve(lnkPath);
            Check(string.Equals(resolved.Target, comspec, StringComparison.OrdinalIgnoreCase), "Resolve .lnk target");
            Check(resolved.Arguments == "/c echo hi", "Resolve .lnk arguments: " + resolved.Arguments);
            Check(string.Equals(resolved.WorkingDirectory, sandbox, StringComparison.OrdinalIgnoreCase), "Resolve .lnk working dir: " + resolved.WorkingDirectory);
            Check(string.Equals(resolved.IconPath, comspec, StringComparison.OrdinalIgnoreCase) && resolved.IconIndex == 0, "Resolve .lnk icon location");

            string iconPath; int iconIndex;
            ShortcutResolver.ParseIconLocation("\"%SystemRoot%\\System32\\shell32.dll\",42", out iconPath, out iconIndex);
            Check(iconPath.EndsWith("shell32.dll", StringComparison.OrdinalIgnoreCase) && iconIndex == 42, "ParseIconLocation quoted + env var");
            ShortcutResolver.ParseIconLocation(@"C:\x\app.exe", out iconPath, out iconIndex);
            Check(iconPath == @"C:\x\app.exe" && iconIndex == 0, "ParseIconLocation no index");
            ShortcutResolver.ParseIconLocation(",0", out iconPath, out iconIndex);
            Check(iconPath == "" && iconIndex == 0, "ParseIconLocation ',0' has empty path");
            ShortcutResolver.ParseIconLocation(" , 5", out iconPath, out iconIndex);
            Check(iconPath == "" && iconIndex == 5, "ParseIconLocation ' , 5' has empty path and index 5");

            ShortcutItem imported = ShortcutImporter.FromPath(lnkPath);
            Check(imported != null && imported.Name == "Test Tool" && string.Equals(imported.Target, comspec, StringComparison.OrdinalIgnoreCase)
                && imported.Arguments == "/c echo hi" && imported.SourcePath == lnkPath, "Import .lnk into shortcut item");

            // a normal exe import
            ShortcutItem exeItem = ShortcutImporter.FromPath(comspec);
            Check(exeItem != null && exeItem.Name == "cmd" && string.Equals(exeItem.Target, comspec, StringComparison.OrdinalIgnoreCase)
                && string.Equals(exeItem.WorkingDirectory, Path.GetDirectoryName(comspec), StringComparison.OrdinalIgnoreCase), "Import exe file");

            // a folder import
            ShortcutItem folderItem = ShortcutImporter.FromPath(sandbox);
            Check(folderItem != null && folderItem.Target == sandbox && folderItem.Name == Path.GetFileName(sandbox), "Import folder");
            Check(ShortcutImporter.FromPath(Path.Combine(sandbox, "does-not-exist.exe")) == null, "Import missing path returns null");

            // ---------- shell actions ----------
            Check(ShellActions.IsPathLike(@"C:\Windows\System32\cmd.exe"), "IsPathLike drive path");
            Check(!ShellActions.IsPathLike("shell:AppsFolder\\Microsoft.WindowsCalculator_8wekyb3d8bbwe!App"), "IsPathLike shell:AppsFolder is false");
            Check(!ShellActions.IsPathLike("https://example.com"), "IsPathLike URL is false");
            Check(string.Equals(ShellActions.GetInstallDirectory(exeItem), Path.GetDirectoryName(comspec), StringComparison.OrdinalIgnoreCase), "GetInstallDirectory for exe");
            Check(ShellActions.GetInstallDirectory(folderItem) == sandbox, "GetInstallDirectory for folder");
            ShortcutItem unresolved = new ShortcutItem(); unresolved.Target = lnkPath; unresolved.Arguments = "";
            Check(ShellActions.GetInstallDirectory(unresolved) == "", "GetInstallDirectory for unresolved .lnk is empty");
            ShortcutItem storeApp = new ShortcutItem(); storeApp.Target = comspec; storeApp.Arguments = "shell:AppsFolder\\foo";
            Check(ShellActions.GetInstallDirectory(storeApp) == "", "GetInstallDirectory for shell:AppsFolder args is empty");

            // launching a real process (writes a marker file)
            ShortcutItem launchItem = new ShortcutItem();
            launchItem.Name = "Launch test";
            launchItem.Target = comspec;
            launchItem.Arguments = "/c echo launched> \"launch_ok.txt\"";
            launchItem.WorkingDirectory = sandbox;
            bool launched = ShellActions.TryLaunch(launchItem, false, null);
            string marker = Path.Combine(sandbox, "launch_ok.txt");
            for (int i = 0; i < 40 && !File.Exists(marker); i++) Thread.Sleep(100);
            Check(launched && File.Exists(marker) && File.ReadAllText(marker).Contains("launched"), "TryLaunch runs target with arguments and working dir");

            // ---------- fixed grid slots (swap / gaps) ----------
            List<ShortcutItem> slotItems = new List<ShortcutItem>();
            ShortcutItem sa = new ShortcutItem(); sa.Id = "sa"; sa.Name = "A"; sa.Slot = 3;
            ShortcutItem sb = new ShortcutItem(); sb.Id = "sb"; sb.Name = "B"; sb.Slot = 3;   // duplicate -> reassigned
            ShortcutItem sc = new ShortcutItem(); sc.Id = "sc"; sc.Name = "C"; sc.Slot = -1;  // missing -> first free
            slotItems.Add(sa); slotItems.Add(sb); slotItems.Add(sc);
            Storage.NormalizeSlots(slotItems);
            Check(sa.Slot == 3 && sb.Slot == 0 && sc.Slot == 1, "NormalizeSlots keeps valid slots and fixes duplicate/missing");
            Check(Storage.NextFreeSlot(slotItems) == 2, "NextFreeSlot returns the first empty cell");
            // swap A(3) and C(1), leaving cell 2 empty
            int tmpSlot = sa.Slot; sa.Slot = sc.Slot; sc.Slot = tmpSlot;
            Check(Storage.NextFreeSlot(slotItems) == 2, "Swap keeps gaps available");
            // moving B(0) into empty cell 2 leaves cell 0 empty
            sb.Slot = 2;
            Check(Storage.NextFreeSlot(slotItems) == 0, "Moving to an empty cell frees the source cell");
            Storage.NormalizeSlots(slotItems);
            Check(sa.Slot == 1 && sb.Slot == 2 && sc.Slot == 3, "NormalizeSlots preserves an intentional gap at 0");
            string serr;
            AppData slotData = new AppData();
            GroupData sg = new GroupData(); sg.Id = "slotgrp"; sg.Name = "Slots"; sg.IconFile = "group_slotgrp.png";
            sg.Items = slotItems; slotData.Groups.Add(sg);
            Check(Storage.Save(data, out serr), "Save base data before slot round-trip");
            string savedMain = File.ReadAllText(Storage.DataFile);
            Check(Storage.Save(slotData, out serr), "Save slot data to data file");
            AppData slotLoaded = Storage.Load(out warning);
            Check(slotLoaded.Groups.Count == 1 && slotLoaded.Groups[0].Items[0].Slot == 1
                && slotLoaded.Groups[0].Items[1].Slot == 2 && slotLoaded.Groups[0].Items[2].Slot == 3,
                "Slot layout (including gap at 0) survives save/load");
            // Old data without slots: all Slot=-1 -> sequential 0..n-1 in list order
            slotLoaded.Groups[0].Items[0].Slot = -1; slotLoaded.Groups[0].Items[1].Slot = -1; slotLoaded.Groups[0].Items[2].Slot = -1;
            Storage.NormalizeSlots(slotLoaded.Groups[0].Items);
            Check(slotLoaded.Groups[0].Items[0].Slot == 0 && slotLoaded.Groups[0].Items[1].Slot == 1 && slotLoaded.Groups[0].Items[2].Slot == 2,
                "Legacy data without slots migrates to sequential cells");
            File.WriteAllText(Storage.DataFile, savedMain);
            data = Storage.Load(out warning);

            // ---------- localization ----------
            Check(Lang.Codes.Length == 5, "Five UI languages registered");
            Check(Lang.NormalizeCode("zh") == Lang.Zh && Lang.NormalizeCode("zh-CN") == Lang.Zh
                && Lang.NormalizeCode("en-US") == Lang.En && Lang.NormalizeCode("ru-RU") == Lang.Ru
                && Lang.NormalizeCode("ko-KR") == Lang.Ko && Lang.NormalizeCode("ja-JP") == Lang.Ja,
                "Language codes normalize");
            string savedLang = Lang.Current;
            bool allFilled = true, placeholdersOk = true;
            System.Text.RegularExpressions.Regex ph = new System.Text.RegularExpressions.Regex(@"\{(\d+)\}");
            int keyCount = 0;
            foreach (string key in Lang.Keys)
            {
                keyCount++;
                int[] counts = new int[Lang.Codes.Length];
                for (int li = 0; li < Lang.Codes.Length; li++)
                {
                    Lang.Set(Lang.Codes[li]);
                    string val = Lang.T(key);
                    if (string.IsNullOrEmpty(val) || val == key)
                    {
                        allFilled = false;
                        Console.WriteLine("  missing translation: " + key + " [" + Lang.Codes[li] + "]");
                    }
                    counts[li] = ph.Matches(val ?? "").Count;
                }
                for (int li = 1; li < counts.Length; li++)
                {
                    if (counts[li] != counts[0])
                    {
                        placeholdersOk = false;
                        Console.WriteLine("  placeholder mismatch: " + key + " [" + Lang.Codes[li] + "] " + counts[li] + " vs " + counts[0]);
                    }
                }
            }
            Lang.Set(savedLang);
            Check(allFilled && keyCount > 100, "All " + keyCount + " localization keys translated in 5 languages");
            Check(placeholdersOk, "Localization format placeholders match across languages");
            Lang.Set("ja");
            Check(Lang.T("cancel") == "キャンセル" && Lang.NativeName("ja") == "日本語" && Lang.FontFamilyName == "Yu Gothic UI", "Japanese language metadata");
            Lang.Set("ru");
            Check(Lang.T("cancel") == "Отмена" && Lang.NativeName("ru") == "Русский" && Lang.FontFamilyName == "Segoe UI", "Russian language metadata");
            Lang.Set("ko");
            Check(Lang.T("cancel") == "취소" && Lang.NativeName("ko") == "한국어" && Lang.FontFamilyName == "Malgun Gothic", "Korean language metadata");
            Lang.Set("en");
            Check(Lang.T("cancel") == "Cancel" && Lang.NativeName("en") == "English", "English language metadata");
            Lang.Set("zh-CN");
            Check(Lang.T("cancel") == "取消" && Lang.NativeName("zh-CN") == "简体中文" && Lang.FontFamilyName == "Microsoft YaHei UI", "Chinese language metadata");
            Check(Lang.T("confirm_remove_item").Contains("{0}") && Lang.T("confirm_remove_item").Contains("{1}"), "Chinese format string intact");

            // ---------- icons ----------
            GroupData g = new GroupData();
            g.Id = IdGen.NewId();
            g.Name = "测试分组";
            g.IconFile = "group_" + g.Id + ".png";
            data.Groups.Add(g);
            IconService.ResetDefaultGroupIcon(g);
            string groupPng = Storage.GetIconPath(g.IconFile);
            string groupIco = Path.Combine(dataDir, "icons", "group_" + g.Id + ".ico");
            Check(File.Exists(groupPng) && File.Exists(groupIco), "Default group icon PNG + ICO written");
            using (Bitmap b = new Bitmap(groupPng)) Check(b.Width == 256 && b.Height == 256, "Group icon PNG is 256x256");
            Bitmap fromIco = IconService.ExtractIconBitmap(groupIco, 0, 48);
            Check(fromIco != null && fromIco.Width == 48 && fromIco.Height == 48, "Generated ICO frames can be extracted by Windows");
            if (fromIco != null) fromIco.Dispose();
            using (Bitmap gi = IconService.GetGroupImage(g))
            {
                Check(gi != null && gi.Width == 256, "GetGroupImage returns cached bitmap");
                using (Bitmap gi2 = IconService.GetGroupImage(g))
                    Check(gi2 != null && object.ReferenceEquals(gi, gi2), "GetGroupImage uses cache for identical file");
            }

            string testPng = Path.Combine(sandbox, "test-image.png");
            using (Bitmap img = MakeTestImage(400, 240)) img.Save(testPng, ImageFormat.Png);
            string testJpg = Path.Combine(sandbox, "test-image.jpg");
            using (Bitmap img = MakeTestImage(300, 300)) img.Save(testJpg, ImageFormat.Jpeg);

            IconService.ApplyGroupImage(g, testPng);
            using (Bitmap gi = IconService.GetGroupImage(g))
            {
                Check(gi != null && gi.Width == 256 && gi.Height == 256, "ApplyGroupImage from PNG (non-square center-cropped)");
                Check(gi != null && gi.GetPixel(2, 2).A == 0, "Group image gets rounded transparent corners");
                Check(gi != null && gi.GetPixel(128, 128).A == 255, "Group image center is opaque");
            }
            using (Bitmap gi = IconService.GetGroupImage(g))
                Check(gi != null, "Group image available after image icon apply");
            IconService.ApplyGroupExtracted(g, comspec, 0);
            using (Bitmap gi = IconService.GetGroupImage(g)) Check(gi != null && gi.Width == 256, "ApplyGroupExtracted from cmd.exe");
            Check(g.IconSource == comspec && g.IconIndex == 0, "Group icon source remembered");

            // item icons
            imported.IconFile = "";
            imported.IconSource = "";
            imported.IconIndex = 0;
            IconService.ApplyItemImage(imported, testJpg);
            Check(imported.IconFile == "item_" + imported.Id + ".png", "ApplyItemImage sets icon file");
            string itemIconPath = Storage.GetIconPath(imported.IconFile);
            using (Bitmap ib = new Bitmap(itemIconPath)) Check(ib.Width == 128 && ib.Height == 128, "Item icon saved as 128x128 PNG");
            using (Bitmap ii = IconService.GetItemImage(imported)) Check(ii != null && ii.Width == 128, "GetItemImage returns custom icon");
            IconService.ApplyItemExtracted(imported, comspec, 0);
            using (Bitmap ii = IconService.GetItemImage(imported)) Check(ii != null, "ApplyItemExtracted + GetItemImage");
            Check(imported.IconSource == comspec, "Item icon source remembered after extraction");
            IconService.ResetItemIcon(imported);
            Check(string.IsNullOrEmpty(imported.IconFile) && !File.Exists(itemIconPath), "ResetItemIcon removes custom icon file");
            using (Bitmap ii = IconService.GetItemImage(imported)) Check(ii != null, "GetItemImage falls back to target icon after reset");
            using (Bitmap fi = IconService.GetItemImage(folderItem)) Check(fi != null, "GetItemImage for folder target");

            // invalid image should throw
            bool threw = false;
            string badFile = Path.Combine(sandbox, "not-an-image.png");
            File.WriteAllText(badFile, "hello");
            try { IconService.ApplyItemImage(imported, badFile); } catch (InvalidOperationException) { threw = true; }
            Check(threw, "ApplyItemImage rejects invalid image");
            threw = false;
            try { IconService.ApplyItemImage(imported, Path.Combine(sandbox, "missing.png")); } catch (InvalidOperationException) { threw = true; }
            Check(threw, "ApplyItemImage rejects missing file");

            // ---------- data model + save/load ----------
            imported.Target = comspec; imported.Arguments = "/c echo hi"; imported.WorkingDirectory = sandbox;
            g.Items.Add(imported);
            g.Items.Add(exeItem);
            g.Items.Add(folderItem);
            string err;
            Check(Storage.Save(data, out err), "Storage.Save succeeds");
            Check(File.Exists(Storage.DataFile), "data.json exists");
            AppData loaded = Storage.Load(out warning);
            Check(warning == null && loaded.Groups.Count == 1 && loaded.Groups[0].Name == "测试分组", "Round-trip group");
            Check(loaded.Groups[0].Items.Count == 3 && loaded.Groups[0].Items[0].Name == "Test Tool" && loaded.Groups[0].Items[1].Name == "cmd", "Round-trip items + order");
            Check(loaded.Groups[0].Items[0].SourcePath == lnkPath && loaded.Groups[0].Items[0].Arguments == "/c echo hi", "Round-trip shortcut fields");

            // theme + per-group window size persistence
            g.WindowWidth = 777;
            g.WindowHeight = 555;
            data.DarkMode = true;
            Storage.Save(data, out err);
            AppData prefs = Storage.Load(out warning);
            Check(prefs.DarkMode && prefs.Groups[0].WindowWidth == 777 && prefs.Groups[0].WindowHeight == 555, "Round-trip dark mode + per-group window size");
            prefs.Groups[0].WindowWidth = -10;
            prefs.Groups[0].WindowHeight = -20;
            Storage.Normalize(prefs);
            Check(prefs.Groups[0].WindowWidth == 0 && prefs.Groups[0].WindowHeight == 0, "Normalize resets negative window sizes");

            // language preference persistence + normalization
            data.Language = "ja";
            Storage.Save(data, out err);
            AppData prefsLang = Storage.Load(out warning);
            Check(prefsLang.Language == "ja", "Round-trip language preference");
            prefsLang.Language = "xx-unknown";
            Storage.Normalize(prefsLang);
            Check(Array.IndexOf(Lang.Codes, prefsLang.Language) >= 0, "Normalize fixes unknown language: " + prefsLang.Language);
            prefsLang.Language = "";
            Storage.Normalize(prefsLang);
            Check(Array.IndexOf(Lang.Codes, prefsLang.Language) >= 0, "Normalize fills missing language: " + prefsLang.Language);

            // reorder simulation (what the grid does) and verify order persists
            ShortcutItem moved = g.Items[2];
            g.Items.RemoveAt(2);
            g.Items.Insert(0, moved);
            Storage.Save(data, out err);
            AppData reordered = Storage.Load(out warning);
            Check(reordered.Groups[0].Items[0].Name == folderItem.Name && reordered.Groups[0].Items[2].Name == "cmd", "Reordered item order persists");

            // corrupt file handling
            string goodJson = File.ReadAllText(Storage.DataFile);
            File.WriteAllText(Storage.DataFile, "{ not valid json !!!");
            string warn2;
            AppData recovered = Storage.Load(out warn2);
            Check(recovered != null && recovered.Groups.Count == 0 && !string.IsNullOrEmpty(warn2), "Corrupt data.json returns warning + empty data");
            bool backupExists = Directory.GetFiles(dataDir, "data.json.corrupt-*").Length > 0;
            Check(backupExists, "Corrupt data.json is backed up");
            File.WriteAllText(Storage.DataFile, goodJson);
            data = Storage.Load(out warning);

            // ---------- desktop entry ----------
            string entry = DesktopEntryService.CreateOrUpdate(g);
            Check(entry.StartsWith(desktopDir, StringComparison.OrdinalIgnoreCase) && entry.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && File.Exists(entry), "Create desktop entry .lnk: " + entry);
            ResolvedShortcut er = ShortcutResolver.Resolve(entry);
            Check(string.Equals(er.Target, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase), "Desktop entry target is current exe");
            Check(er.Arguments == "--group " + g.Id, "Desktop entry args: " + er.Arguments);
            Check(string.Equals(er.IconPath, groupIco, StringComparison.OrdinalIgnoreCase) && er.IconIndex == 0, "Desktop entry icon points to group .ico: " + er.IconPath);
            Check(er.Description.Contains(g.Name), "Desktop entry description contains group name");
            Check(DesktopEntryService.HasValidEntry(g), "HasValidEntry true");

            // update keeps same path
            string entry2 = DesktopEntryService.CreateOrUpdate(g);
            Check(entry2 == entry, "CreateOrUpdate reuses existing desktop entry path");

            // icon change refresh keeps path and exists
            IconService.ApplyGroupImage(g, testJpg);
            DesktopEntryService.Refresh(g);
            Check(File.Exists(entry) && g.DesktopShortcut == entry, "Refresh after icon change keeps desktop entry");

            // rename moves desktop entry too
            string oldEntry = g.DesktopShortcut;
            g.Name = "重命名后的分组";
            DesktopEntryService.UpdateAfterRename(g);
            Check(!File.Exists(oldEntry) || string.Equals(oldEntry, g.DesktopShortcut, StringComparison.OrdinalIgnoreCase), "Rename removes old desktop entry file");
            Check(File.Exists(g.DesktopShortcut) && Path.GetFileName(g.DesktopShortcut) == "重命名后的分组.lnk", "Rename renames desktop entry file: " + g.DesktopShortcut);
            ResolvedShortcut er2 = ShortcutResolver.Resolve(g.DesktopShortcut);
            Check(er2.Description.Contains("重命名后的分组") && er2.Arguments == "--group " + g.Id, "Rename updates desktop entry content");

            // unique naming when creating anew while file exists
            string firstEntry = g.DesktopShortcut;
            g.DesktopShortcut = "";
            string secondEntry = DesktopEntryService.CreateOrUpdate(g);
            Check(secondEntry != firstEntry && File.Exists(secondEntry) && Path.GetFileName(secondEntry) == "重命名后的分组 (2).lnk", "Duplicate name gets unique desktop entry: " + Path.GetFileName(secondEntry));

            // remove only removes tracked entry and clears field
            DesktopEntryService.Remove(g);
            Check(!File.Exists(secondEntry) && File.Exists(firstEntry) && g.DesktopShortcut == "", "Remove deletes tracked desktop entry only");

            // invalid names are sanitized
            string san = DesktopEntryService.SanitizeFileName("a\\b/c:d*e?f\"g<h>i|j.");
            Check(san.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && san.Length > 0, "SanitizeFileName removes invalid chars: " + san);
            Check(DesktopEntryService.SanitizeFileName("   ") == "分组", "SanitizeFileName handles empty names");

            // ---------- deletion helpers ----------
            g.Items.Clear();
            string gif = Storage.GetIconPath(g.IconFile);
            IconService.DeleteGroupIcons(g);
            Check(!File.Exists(gif) && !File.Exists(groupIco), "DeleteGroupIcons removes PNG and ICO");
        }
    }
}
