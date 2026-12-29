using System;
using System.Collections.Generic;
using System.IO;

namespace CS1Skins
{
    /// <summary>Favourites and hidden names for the lists. Kept on this computer, not in the city.</summary>
    public static class Keep
    {
        private static readonly HashSet<string> Favourites = new HashSet<string>();
        private static readonly HashSet<string> Hidden = new HashSet<string>();
        private static bool _loaded;

        public static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            Favourites.Clear();
            Hidden.Clear();
            try
            {
                string path = PathOf();
                if (!File.Exists(path)) return;
                Read(File.ReadAllLines(path));
            }
            catch (Exception) { }
        }

        public static void Read(string[] lines)
        {
            Favourites.Clear();
            Hidden.Clear();
            _loaded = true;
            if (lines == null) return;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line == null || line.Length < 3) continue;
                int split = line.IndexOf(' ');
                if (split <= 0 || split == line.Length - 1) continue;
                string kind = line.Substring(0, split);
                string name = line.Substring(split + 1);
                if (kind == "fav") Favourites.Add(name);
                else if (kind == "hide") Hidden.Add(name);
            }
        }

        public static string[] Write()
        {
            List<string> lines = new List<string>();
            foreach (string name in Favourites) lines.Add("fav " + name);
            foreach (string name in Hidden) lines.Add("hide " + name);
            lines.Sort(StringComparer.Ordinal);
            return lines.ToArray();
        }

        public static bool IsFavourite(string kind, string name)
        {
            Load();
            return name != null && Favourites.Contains(Key(kind, name));
        }

        public static bool IsHidden(string kind, string name)
        {
            Load();
            return name != null && Hidden.Contains(Key(kind, name));
        }

        public static void ToggleFavourite(string kind, string name)
        {
            Load();
            string key = Key(kind, name);
            if (!Favourites.Add(key)) Favourites.Remove(key);
            else Hidden.Remove(key);
            Save();
        }

        public static void ToggleHidden(string kind, string name)
        {
            Load();
            string key = Key(kind, name);
            if (!Hidden.Add(key)) Hidden.Remove(key);
            else Favourites.Remove(key);
            Save();
        }

        /// <summary>Favourites first, then the rest. Hidden names stay out unless the player is searching.</summary>
        public static List<T> Order<T>(List<T> all, string kind, Func<T, string> nameOf, bool searching) where T : class
        {
            Load();
            List<T> fav = new List<T>();
            List<T> rest = new List<T>();
            List<T> hidden = new List<T>();
            for (int i = 0; i < all.Count; i++)
            {
                string name = nameOf(all[i]);
                if (IsHidden(kind, name))
                {
                    if (searching) hidden.Add(all[i]);
                    continue;
                }
                if (IsFavourite(kind, name)) fav.Add(all[i]);
                else rest.Add(all[i]);
            }
            fav.AddRange(rest);
            fav.AddRange(hidden);
            return fav;
        }

        private static string Key(string kind, string name)
        {
            return kind + ":" + name;
        }

        private static void Save()
        {
            try { File.WriteAllLines(PathOf(), Write()); }
            catch (Exception) { }
        }

        private static string PathOf()
        {
            return Path.Combine(ColossalFramework.IO.DataLocation.localApplicationData, "CS1_Skins-lists.txt");
        }
    }
}
