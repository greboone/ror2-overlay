using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media.Imaging;
using RoR2Companion.LiveSync;

namespace RoR2Companion.UI
{
    /// <summary>
    /// Fast, cached loader for real Risk of Rain 2 PNG icons (items, survivor portraits, skill icons).
    /// Search order:
    ///   1) %LocalAppData%\RoR2Companion\assets\...  (official in-game textures auto-exported by BepInEx Bridge!)
    ///   2) <AppFolder>\assets\...                   (official wiki icons synced by sync-icons.ps1!)
    /// </summary>
    public static class AssetIconLoader
    {
        public static readonly string LocalExportRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RoR2Companion",
            "assets");

        public static readonly string AppBundleRoot = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "assets");

        public static readonly string ExportMarkerPath = Path.Combine(LocalExportRoot, "export_done.txt");

        private static readonly Dictionary<string, BitmapImage> Cache = new Dictionary<string, BitmapImage>(StringComparer.OrdinalIgnoreCase);
        private static readonly object SyncLock = new object();

        public static void ClearCache()
        {
            lock (SyncLock)
            {
                Cache.Clear();
            }
        }

        public static BitmapImage GetItemIcon(ItemInfo item)
        {
            if (item == null) return null;
            string key = "item:" + item.Id;
            lock (SyncLock)
            {
                BitmapImage cached;
                if (Cache.TryGetValue(key, out cached)) return cached;
            }

            IList<string> candidates = RoR2InternalMapper.GetCandidateAssetNamesForItem(item);
            BitmapImage img = LoadFirstMatching("items", candidates);

            lock (SyncLock)
            {
                Cache[key] = img;
            }
            return img;
        }

        public static BitmapImage GetSurvivorPortrait(SurvivorInfo sv)
        {
            if (sv == null) return null;
            string key = "sv:" + sv.Id;
            lock (SyncLock)
            {
                BitmapImage cached;
                if (Cache.TryGetValue(key, out cached)) return cached;
            }

            IList<string> candidates = RoR2InternalMapper.GetCandidateAssetNamesForSurvivor(sv);
            BitmapImage img = LoadFirstMatching("survivors", candidates);

            lock (SyncLock)
            {
                Cache[key] = img;
            }
            return img;
        }

        public static BitmapImage GetSkillIcon(SurvivorInfo sv, string slot)
        {
            if (sv == null || string.IsNullOrEmpty(slot)) return null;
            string key = "skill:" + sv.Id + ":" + slot;
            lock (SyncLock)
            {
                BitmapImage cached;
                if (Cache.TryGetValue(key, out cached)) return cached;
            }

            IList<string> bodyNames = RoR2InternalMapper.GetCandidateAssetNamesForSurvivor(sv);
            List<string> candidates = new List<string>();
            for (int i = 0; i < bodyNames.Count; i++)
            {
                candidates.Add(bodyNames[i] + "_" + slot);
            }

            BitmapImage img = LoadFirstMatching("skills", candidates);

            lock (SyncLock)
            {
                Cache[key] = img;
            }
            return img;
        }

        private static BitmapImage LoadFirstMatching(string subfolder, IList<string> names)
        {
            string[] roots = new string[] { LocalExportRoot, AppBundleRoot };
            for (int r = 0; r < roots.Length; r++)
            {
                string dir = Path.Combine(roots[r], subfolder);
                if (!Directory.Exists(dir)) continue;

                for (int i = 0; i < names.Count; i++)
                {
                    string safe = SanitizeFileName(names[i]);
                    if (string.IsNullOrEmpty(safe)) continue;

                    string p = Path.Combine(dir, safe + ".png");
                    if (File.Exists(p))
                    {
                        BitmapImage bi = LoadFrozenBitmap(p);
                        if (bi != null) return bi;
                    }
                }
            }
            return null;
        }

        private static BitmapImage LoadFrozenBitmap(string filePath)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(filePath);
                if (bytes == null || bytes.Length < 64) return null;
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    BitmapImage bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.StreamSource = ms;
                    bi.EndInit();
                    bi.Freeze();
                    return bi;
                }
            }
            catch
            {
                return null;
            }
        }

        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            char[] invalid = Path.GetInvalidFileNameChars();
            string res = name.Trim();
            for (int i = 0; i < invalid.Length; i++)
                res = res.Replace(invalid[i], '_');
            return res;
        }
    }
}
