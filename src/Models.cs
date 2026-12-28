using System;
using System.Collections.Generic;

namespace ShortcutBox
{
    public class AppData
    {
        public int Version { get; set; }
        public bool DarkMode { get; set; }
        public string Language { get; set; }
        public List<GroupData> Groups { get; set; }

        public AppData()
        {
            Version = 1;
            DarkMode = false;
            Language = "";
            Groups = new List<GroupData>();
        }
    }

    public class GroupData
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string IconFile { get; set; }
        public string IconSource { get; set; }
        public int IconIndex { get; set; }
        public string DesktopShortcut { get; set; }
        public int WindowWidth { get; set; }
        public int WindowHeight { get; set; }
        public List<ShortcutItem> Items { get; set; }

        public GroupData()
        {
            Id = "";
            Name = "";
            IconFile = "";
            IconSource = "";
            DesktopShortcut = "";
            WindowWidth = 0;
            WindowHeight = 0;
            Items = new List<ShortcutItem>();
        }
    }

    public class ShortcutItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Target { get; set; }
        public string Arguments { get; set; }
        public string WorkingDirectory { get; set; }
        public string SourcePath { get; set; }
        public string IconFile { get; set; }
        public string IconSource { get; set; }
        public int IconIndex { get; set; }
        public int Slot { get; set; }

        public ShortcutItem()
        {
            Id = "";
            Name = "";
            Target = "";
            Arguments = "";
            WorkingDirectory = "";
            SourcePath = "";
            IconFile = "";
            IconSource = "";
            IconIndex = 0;
            Slot = -1;
        }
    }

    public static class IdGen
    {
        public static string NewId()
        {
            return Guid.NewGuid().ToString("N").Substring(0, 12);
        }
    }
}
