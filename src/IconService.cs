using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace ShortcutBox
{
    public static class IconService
    {
        private static readonly Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();
        private static readonly object sync = new object();
        private static readonly int[] IcoSizes = new int[] { 16, 24, 32, 48, 64, 128, 256 };

        private static readonly int[][] Palettes = new int[][]
        {
            new int[] { 0x4F7CFF, 0x7B5CFF },
            new int[] { 0x19B98B, 0x0E9FA8 },
            new int[] { 0xFF9A4D, 0xFF6259 },
            new int[] { 0x9B6BFF, 0x6A4BE8 },
            new int[] { 0xFF6FA5, 0xE1488C },
            new int[] { 0x2FB7E8, 0x2D7BFF },
            new int[] { 0xF5B62E, 0xF07A2B },
            new int[] { 0x3AC0A0, 0x2A8CE0 }
        };

        // ---------- cache helpers ----------

        private static bool TryCache(string key, out Bitmap bmp)
        {
            lock (sync) { return cache.TryGetValue(key, out bmp); }
        }

        private static void CachePut(string key, Bitmap bmp)
        {
            lock (sync)
            {
                Bitmap existing;
                if (cache.TryGetValue(key, out existing))
                {
                    // Another caller cached the same key first; keep the existing one.
                    if (!ReferenceEquals(existing, bmp) && bmp != null) bmp.Dispose();
                    return;
                }
                cache[key] = bmp;
            }
        }

        private static void RemoveCachePrefix(string prefix)
        {
            lock (sync)
            {
                List<string> keys = new List<string>();
                foreach (string k in cache.Keys)
                    if (k.StartsWith(prefix, StringComparison.Ordinal)) keys.Add(k);
                foreach (string k in keys) cache.Remove(k);
            }
        }

        public static void InvalidateGroup(GroupData g)
        {
            if (g == null) return;
            RemoveCachePrefix("g|" + g.Id + "|");
        }

        public static void InvalidateItem(ShortcutItem item)
        {
            if (item == null) return;
            if (!string.IsNullOrEmpty(item.IconFile)) RemoveCachePrefix("f|" + item.IconFile + "|");
        }

        // ---------- colors / gradients ----------

        private static int StableHash(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                if (s != null)
                {
                    foreach (char c in s) { h ^= c; h *= 16777619; }
                }
                return (int)(h & 0x7fffffff);
            }
        }

        public static void GetFallbackGradient(string seed, out Color c1, out Color c2)
        {
            int pi = StableHash(seed ?? "") % Palettes.Length;
            int a = Palettes[pi][0];
            int b = Palettes[pi][1];
            c1 = Color.FromArgb(255, (a >> 16) & 255, (a >> 8) & 255, a & 255);
            c2 = Color.FromArgb(255, (b >> 16) & 255, (b >> 8) & 255, b & 255);
        }

        // ---------- default icons ----------

        public static Bitmap CreateDefaultGroupIcon(string seed)
        {
            Bitmap bmp = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);
                Color c1, c2;
                GetFallbackGradient(seed, out c1, out c2);
                using (GraphicsPath bg = RoundPath(0, 0, 256, 256, 58))
                using (LinearGradientBrush grad = new LinearGradientBrush(new Rectangle(0, 0, 256, 256), c1, c2, 45f))
                {
                    g.FillPath(grad, bg);
                    GraphicsState st = g.Save();
                    g.SetClip(bg);
                    using (SolidBrush deco = new SolidBrush(Color.FromArgb(26, 255, 255, 255)))
                    {
                        g.FillEllipse(deco, 136, -70, 200, 200);
                        g.FillEllipse(deco, -80, 146, 180, 180);
                    }
                    g.Restore(st);
                }
                // soft shadow under the folder
                using (SolidBrush shadow = new SolidBrush(Color.FromArgb(28, 0, 0, 0)))
                    g.FillPath(shadow, RoundPath(52, 104, 156, 96, 20));
                // folder tab
                using (SolidBrush tab = new SolidBrush(Color.FromArgb(214, 255, 255, 255)))
                    g.FillPath(tab, RoundPath(54, 76, 90, 56, 16));
                // folder body
                using (SolidBrush body = new SolidBrush(Color.White))
                    g.FillPath(body, RoundPath(50, 96, 156, 96, 20));
                // subtle inner line to suggest a document inside
                using (SolidBrush line = new SolidBrush(Color.FromArgb(34, c1)))
                {
                    g.FillPath(line, RoundPath(74, 124, 108, 14, 7));
                    g.FillPath(line, RoundPath(74, 148, 70, 12, 6));
                }
            }
            return bmp;
        }

        public static Bitmap CreateAppIconBitmap()
        {
            Bitmap bmp = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);
                Color c1 = Color.FromArgb(255, 0x4F, 0x7C, 0xFF);
                Color c2 = Color.FromArgb(255, 0x7B, 0x5C, 0xFF);
                using (GraphicsPath bg = RoundPath(0, 0, 256, 256, 58))
                using (LinearGradientBrush grad = new LinearGradientBrush(new Rectangle(0, 0, 256, 256), c1, c2, 45f))
                {
                    g.FillPath(grad, bg);
                    GraphicsState st = g.Save();
                    g.SetClip(bg);
                    using (SolidBrush deco = new SolidBrush(Color.FromArgb(24, 255, 255, 255)))
                    {
                        g.FillEllipse(deco, 136, -70, 200, 200);
                        g.FillEllipse(deco, -80, 146, 180, 180);
                    }
                    g.Restore(st);
                }
                int[] xs = new int[] { 52, 140 };
                int[] ys = new int[] { 52, 140 };
                for (int r = 0; r < 2; r++)
                {
                    for (int c = 0; c < 2; c++)
                    {
                        bool faint = (r == 1 && c == 1);
                        using (SolidBrush b = new SolidBrush(faint ? Color.FromArgb(150, 255, 255, 255) : Color.White))
                            g.FillPath(b, RoundPath(xs[c], ys[r], 64, 64, 18));
                    }
                }
            }
            return bmp;
        }

        // ---------- geometry helpers ----------

        private static GraphicsPath RoundPath(float x, float y, float w, float h, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (w <= 0 || h <= 0) return p;
            float d = Math.Min(radius * 2f, Math.Min(w, h));
            if (d <= 0.2f)
            {
                p.AddRectangle(new RectangleF(x, y, w, h));
                return p;
            }
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // ---------- image conversion ----------

        public static Bitmap CreateSquareBitmap(Image src, int size, bool roundCorners, float cornerRadiusRatio)
        {
            if (src == null) return null;
            Bitmap tmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(tmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float sw = src.Width, sh = src.Height;
                float side = Math.Min(sw, sh);
                RectangleF srcRect = new RectangleF((sw - side) / 2f, (sh - side) / 2f, side, side);
                g.DrawImage(src, new RectangleF(0, 0, size, size), srcRect, GraphicsUnit.Pixel);
            }
            if (!roundCorners) return tmp;

            Bitmap result = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(result))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                using (GraphicsPath path = RoundPath(0, 0, size, size, size * cornerRadiusRatio))
                using (TextureBrush tb = new TextureBrush(tmp, WrapMode.Clamp))
                {
                    g.FillPath(tb, path);
                }
            }
            tmp.Dispose();
            return result;
        }

        public static Bitmap LoadImageFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            string ext = "";
            try { ext = Path.GetExtension(path).ToLowerInvariant(); }
            catch { }
            if (ext == ".ico")
            {
                Bitmap b = ExtractIconBitmap(path, 0, 256);
                if (b != null) return b;
                try
                {
                    using (Icon ic = new Icon(path, 256, 256))
                    {
                        using (Bitmap raw = ic.ToBitmap())
                            return raw.Clone(new Rectangle(0, 0, raw.Width, raw.Height), PixelFormat.Format32bppArgb);
                    }
                }
                catch { }
                return null;
            }
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                using (MemoryStream ms = new MemoryStream(bytes))
                using (Image img = Image.FromStream(ms))
                {
                    Bitmap bmp = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.Transparent);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(img, new Rectangle(0, 0, img.Width, img.Height), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel);
                    }
                    return bmp;
                }
            }
            catch { return null; }
        }

        private static Bitmap LoadBitmapFromFile(string path)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                using (MemoryStream ms = new MemoryStream(bytes))
                using (Image img = Image.FromStream(ms))
                {
                    Bitmap bmp = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.Transparent);
                        g.DrawImage(img, new Rectangle(0, 0, img.Width, img.Height), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel);
                    }
                    return bmp;
                }
            }
            catch { return null; }
        }

        // ---------- group icons ----------

        private static void SaveGroupIconFiles(Bitmap icon256, GroupData g)
        {
            if (string.IsNullOrEmpty(g.IconFile)) g.IconFile = "group_" + g.Id + ".png";
            string pngPath = Storage.GetIconPath(g.IconFile);
            string baseName = Path.GetFileNameWithoutExtension(g.IconFile);
            string icoPath = Storage.GetIconPath(baseName + ".ico");
            Directory.CreateDirectory(Storage.IconsDir);
            using (Bitmap copy = new Bitmap(icon256.Width, icon256.Height, PixelFormat.Format32bppArgb))
            {
                using (Graphics gr = Graphics.FromImage(copy))
                {
                    gr.Clear(Color.Transparent);
                    gr.DrawImage(icon256, new Rectangle(0, 0, copy.Width, copy.Height), 0, 0, icon256.Width, icon256.Height, GraphicsUnit.Pixel);
                }
                copy.Save(pngPath, ImageFormat.Png);
            }
            SaveIco(icon256, icoPath, IcoSizes);
        }

        public static string EnsureGroupIconFiles(GroupData g)
        {
            if (string.IsNullOrEmpty(g.IconFile)) g.IconFile = "group_" + g.Id + ".png";
            string png = Storage.GetIconPath(g.IconFile);
            string baseName = Path.GetFileNameWithoutExtension(g.IconFile);
            string ico = Storage.GetIconPath(baseName + ".ico");
            try
            {
                Directory.CreateDirectory(Storage.IconsDir);
                if (!File.Exists(png))
                {
                    using (Bitmap b = CreateDefaultGroupIcon(g.Id)) SaveGroupIconFiles(b, g);
                }
                else if (!File.Exists(ico))
                {
                    using (Bitmap b = LoadBitmapFromFile(png))
                    {
                        if (b != null) SaveIco(b, ico, IcoSizes);
                    }
                }
                if (!File.Exists(ico))
                {
                    using (Bitmap b = CreateDefaultGroupIcon(g.Id)) SaveGroupIconFiles(b, g);
                }
            }
            catch { }
            return ico;
        }

        public static void ResetDefaultGroupIcon(GroupData g)
        {
            g.IconFile = "group_" + g.Id + ".png";
            using (Bitmap b = CreateDefaultGroupIcon(g.Id)) SaveGroupIconFiles(b, g);
            g.IconSource = "";
            g.IconIndex = 0;
            InvalidateGroup(g);
        }

        public static void ApplyGroupImage(GroupData g, string imagePath)
        {
            using (Bitmap src = LoadImageFile(imagePath))
            {
                if (src == null)
                    throw new InvalidOperationException("无法读取图片文件。请使用 PNG、JPG、BMP、GIF 或 ICO 格式的图片。");
                using (Bitmap square = CreateSquareBitmap(src, 256, true, 0.22f))
                    SaveGroupIconFiles(square, g);
            }
            g.IconSource = "";
            g.IconIndex = 0;
            InvalidateGroup(g);
        }

        public static void ApplyGroupExtracted(GroupData g, string sourcePath, int index)
        {
            using (Bitmap bmp = ExtractIconBitmap(sourcePath, index, 256))
            {
                if (bmp == null)
                    throw new InvalidOperationException("无法从该文件提取图标。请换一个文件或图标序号重试。");
                using (Bitmap rounded = CreateSquareBitmap(bmp, 256, true, 0.22f))
                    SaveGroupIconFiles(rounded, g);
            }
            g.IconSource = sourcePath;
            g.IconIndex = index;
            InvalidateGroup(g);
        }

        public static Bitmap GetGroupImage(GroupData g)
        {
            if (g == null) return null;
            string file = string.IsNullOrEmpty(g.IconFile) ? "group_" + g.Id + ".png" : g.IconFile;
            string path = Storage.GetIconPath(file);
            if (!File.Exists(path))
            {
                try
                {
                    g.IconFile = file;
                    using (Bitmap b = CreateDefaultGroupIcon(g.Id)) SaveGroupIconFiles(b, g);
                }
                catch { }
            }
            if (!File.Exists(path)) return null;
            long ticks = 0, len = 0;
            try { FileInfo fi = new FileInfo(path); ticks = fi.LastWriteTimeUtc.Ticks; len = fi.Length; }
            catch { }
            string key = "g|" + g.Id + "|" + file + "|" + ticks + "|" + len;
            Bitmap cached;
            if (TryCache(key, out cached)) return cached;
            Bitmap loaded = LoadBitmapFromFile(path);
            if (loaded == null) return null;
            CachePut(key, loaded);
            TryCache(key, out cached);
            return cached;
        }

        public static void DeleteGroupIcons(GroupData g)
        {
            if (g == null || string.IsNullOrEmpty(g.IconFile)) return;
            try
            {
                string png = Storage.GetIconPath(g.IconFile);
                string ico = Storage.GetIconPath(Path.GetFileNameWithoutExtension(g.IconFile) + ".ico");
                if (File.Exists(png)) File.Delete(png);
                if (File.Exists(ico)) File.Delete(ico);
            }
            catch { }
            InvalidateGroup(g);
        }

        // ---------- item icons ----------

        private static void SaveItemPng(ShortcutItem item, Bitmap icon128)
        {
            string name = "item_" + item.Id + ".png";
            string path = Storage.GetIconPath(name);
            Directory.CreateDirectory(Storage.IconsDir);
            using (Bitmap square = CreateSquareBitmap(icon128, 128, false, 0f))
                square.Save(path, ImageFormat.Png);
            item.IconFile = name;
        }

        public static void ApplyItemImage(ShortcutItem item, string imagePath)
        {
            using (Bitmap src = LoadImageFile(imagePath))
            {
                if (src == null)
                    throw new InvalidOperationException("无法读取图片文件。请使用 PNG、JPG、BMP、GIF 或 ICO 格式的图片。");
                SaveItemPng(item, src);
            }
            item.IconSource = "";
            item.IconIndex = 0;
            InvalidateItem(item);
        }

        public static void ApplyItemExtracted(ShortcutItem item, string sourcePath, int index)
        {
            using (Bitmap bmp = ExtractIconBitmap(sourcePath, index, 128))
            {
                if (bmp == null)
                    throw new InvalidOperationException("无法从该文件提取图标。请换一个文件或图标序号重试。");
                SaveItemPng(item, bmp);
            }
            item.IconSource = sourcePath;
            item.IconIndex = index;
            InvalidateItem(item);
        }

        public static void ResetItemIcon(ShortcutItem item)
        {
            if (item == null) return;
            string oldFile = item.IconFile;
            item.IconFile = "";
            item.IconSource = "";
            item.IconIndex = 0;
            if (!string.IsNullOrEmpty(oldFile))
            {
                RemoveCachePrefix("f|" + oldFile + "|");
                try
                {
                    string path = Storage.GetIconPath(oldFile);
                    if (File.Exists(path)) File.Delete(path);
                }
                catch { }
            }
        }

        public static void DeleteItemIcon(ShortcutItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.IconFile)) return;
            string oldFile = item.IconFile;
            RemoveCachePrefix("f|" + oldFile + "|");
            try
            {
                string path = Storage.GetIconPath(oldFile);
                if (File.Exists(path)) File.Delete(path);
            }
            catch { }
        }

        public static Bitmap GetItemImage(ShortcutItem item)
        {
            if (item == null) return null;
            if (!string.IsNullOrEmpty(item.IconFile))
            {
                string path = Storage.GetIconPath(item.IconFile);
                if (File.Exists(path))
                {
                    long ticks = 0, len = 0;
                    try { FileInfo fi = new FileInfo(path); ticks = fi.LastWriteTimeUtc.Ticks; len = fi.Length; }
                    catch { }
                    string key = "f|" + item.IconFile + "|" + ticks + "|" + len;
                    Bitmap c;
                    if (TryCache(key, out c)) return c;
                    Bitmap b = LoadBitmapFromFile(path);
                    if (b != null)
                    {
                        CachePut(key, b);
                        TryCache(key, out c);
                        return c;
                    }
                }
            }

            string source = "";
            int index = 0;
            if (!string.IsNullOrEmpty(item.IconSource))
            {
                source = item.IconSource;
                index = item.IconIndex;
            }
            else if (!string.IsNullOrEmpty(item.Target) && IsSafeFilePath(item.Target))
            {
                source = item.Target;
                index = 0;
            }
            if (source.Length == 0) return null;

            bool sourceExists = false, targetFileExists = false, targetDirExists = false;
            try
            {
                sourceExists = File.Exists(source);
                if (!string.IsNullOrEmpty(item.Target) && IsSafeFilePath(item.Target))
                {
                    targetFileExists = File.Exists(item.Target);
                    targetDirExists = Directory.Exists(item.Target);
                }
            }
            catch { }
            if (!sourceExists)
            {
                if (targetFileExists || targetDirExists)
                {
                    source = item.Target;
                    index = 0;
                }
                else return null;
            }

            string ext = "";
            try { ext = Path.GetExtension(source).ToLowerInvariant(); }
            catch { }
            long st = 0;
            try { if (File.Exists(source)) st = File.GetLastWriteTimeUtc(source).Ticks; }
            catch { }
            string key2 = "s|" + source.ToLowerInvariant() + "|" + index + "|" + st;
            Bitmap cached2;
            if (TryCache(key2, out cached2)) return cached2;

            Bitmap result = null;
            try
            {
                if (Directory.Exists(source))
                {
                    result = ExtractShellBitmap(source, 48);
                }
                else if (ext == ".lnk" || ext == ".url")
                {
                    result = ExtractIconBitmap(source, 0, 64);
                    if (result == null) result = ExtractAssociated(source, 64);
                    if (result == null) result = ExtractShellBitmap(source, 48);
                }
                else
                {
                    result = ExtractIconBitmap(source, index, 64);
                    if (result == null && index != 0) result = ExtractIconBitmap(source, 0, 64);
                    if (result == null) result = ExtractAssociated(source, 64);
                    if (result == null) result = ExtractShellBitmap(source, 48);
                }
            }
            catch { result = null; }
            CachePut(key2, result);
            TryCache(key2, out cached2);
            return cached2;
        }

        private static bool IsSafeFilePath(string p)
        {
            if (string.IsNullOrEmpty(p)) return false;
            if (p.IndexOf('\0') >= 0) return false;
            try { return Path.IsPathRooted(p); }
            catch { return false; }
        }

        // ---------- win32 icon extraction ----------

        public static Bitmap ExtractIconBitmap(string file, int index, int size)
        {
            if (string.IsNullOrEmpty(file)) return null;
            try { if (!File.Exists(file)) return null; }
            catch { return null; }
            IntPtr hicon = IntPtr.Zero;
            uint iconId = 0;
            try
            {
                uint n = NativeMethods.PrivateExtractIcons(file, index, size, size, out hicon, out iconId, 1, 0);
                if (n == 0 || hicon == IntPtr.Zero) return null;
                using (Icon ic = Icon.FromHandle(hicon))
                    return IconToBitmap(ic, size);
            }
            catch { return null; }
            finally
            {
                if (hicon != IntPtr.Zero) NativeMethods.DestroyIcon(hicon);
            }
        }

        private static Bitmap ExtractAssociated(string file, int size)
        {
            try
            {
                using (Icon ic = Icon.ExtractAssociatedIcon(file))
                {
                    if (ic == null) return null;
                    return IconToBitmap(ic, Math.Min(size, 48));
                }
            }
            catch { return null; }
        }

        private static Bitmap ExtractShellBitmap(string path, int size)
        {
            try
            {
                NativeMethods.SHFILEINFO shinfo;
                IntPtr res = NativeMethods.SHGetFileInfo(path, 0, out shinfo,
                    (uint)Marshal.SizeOf(typeof(NativeMethods.SHFILEINFO)), 0x100);
                if (res == IntPtr.Zero || shinfo.hIcon == IntPtr.Zero) return null;
                try
                {
                    using (Icon ic = Icon.FromHandle(shinfo.hIcon))
                        return IconToBitmap(ic, size);
                }
                finally
                {
                    NativeMethods.DestroyIcon(shinfo.hIcon);
                }
            }
            catch { return null; }
        }

        private static Bitmap IconToBitmap(Icon ic, int size)
        {
            if (size < 8) size = 8;
            try
            {
                using (Icon sized = new Icon(ic, size, size))
                using (Bitmap raw = sized.ToBitmap())
                {
                    if (raw.Width > 0 && raw.Height > 0)
                        return raw.Clone(new Rectangle(0, 0, raw.Width, raw.Height), PixelFormat.Format32bppArgb);
                }
            }
            catch { }
            try
            {
                Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawIcon(ic, new Rectangle(0, 0, size, size));
                }
                return bmp;
            }
            catch { return null; }
        }

        // ---------- ICO writer (32bpp DIB frames, max compatibility) ----------

        private static Bitmap ResizeBitmap(Image src, int size)
        {
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.DrawImage(src, new Rectangle(0, 0, size, size), new Rectangle(0, 0, src.Width, src.Height), GraphicsUnit.Pixel);
            }
            return bmp;
        }

        private static byte[] BuildDibFrame(Bitmap bmp)
        {
            int w = bmp.Width, h = bmp.Height;
            BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            byte[] pixels = new byte[w * h * 4];
            try
            {
                int stride = data.Stride;
                for (int y = 0; y < h; y++)
                {
                    IntPtr rowPtr = IntPtr.Add(data.Scan0, y * stride);
                    Marshal.Copy(rowPtr, pixels, y * w * 4, w * 4);
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }

            int maskStride = ((w + 31) / 32) * 4;
            int maskSize = maskStride * h;
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                // BITMAPINFOHEADER
                bw.Write((int)40);
                bw.Write((int)w);
                bw.Write((int)(h * 2));
                bw.Write((short)1);
                bw.Write((short)32);
                bw.Write((int)0);
                bw.Write((int)(pixels.Length + maskSize));
                bw.Write((int)0);
                bw.Write((int)0);
                bw.Write((int)0);
                bw.Write((int)0);
                // XOR pixel data, bottom-up BGRA
                for (int y = h - 1; y >= 0; y--)
                    bw.Write(pixels, y * w * 4, w * 4);
                // AND mask, bottom-up, 1 = transparent
                byte[] maskRow = new byte[maskStride];
                for (int y = h - 1; y >= 0; y--)
                {
                    Array.Clear(maskRow, 0, maskStride);
                    int rowBase = y * w * 4;
                    for (int x = 0; x < w; x++)
                    {
                        if (pixels[rowBase + x * 4 + 3] == 0)
                            maskRow[x / 8] |= (byte)(0x80 >> (x % 8));
                    }
                    bw.Write(maskRow, 0, maskStride);
                }
                bw.Flush();
                return ms.ToArray();
            }
        }

        public static void SaveIco(Bitmap source, string icoPath, int[] sizes)
        {
            if (source == null) throw new ArgumentNullException("source");
            if (sizes == null || sizes.Length == 0) sizes = IcoSizes;
            List<byte[]> frames = new List<byte[]>();
            for (int i = 0; i < sizes.Length; i++)
            {
                using (Bitmap resized = ResizeBitmap(source, sizes[i]))
                    frames.Add(BuildDibFrame(resized));
            }
            Directory.CreateDirectory(Path.GetDirectoryName(icoPath));
            using (FileStream fs = new FileStream(icoPath, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                bw.Write((short)0);
                bw.Write((short)1);
                bw.Write((short)frames.Count);
                int offset = 6 + 16 * frames.Count;
                for (int i = 0; i < frames.Count; i++)
                {
                    int s = sizes[i];
                    bw.Write((byte)(s >= 256 ? 0 : s));
                    bw.Write((byte)(s >= 256 ? 0 : s));
                    bw.Write((byte)0);
                    bw.Write((byte)0);
                    bw.Write((short)1);
                    bw.Write((short)32);
                    bw.Write((int)frames[i].Length);
                    bw.Write((int)offset);
                    offset += frames[i].Length;
                }
                for (int i = 0; i < frames.Count; i++)
                    bw.Write(frames[i]);
            }
        }
    }
}
