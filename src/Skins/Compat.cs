using System;
using System.Reflection;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>Starts the small NetworkSkins.dll when that file is ours.</summary>
    public static class Compat
    {
        private static object _manager;

        public static void Start()
        {
            _manager = null;
            Assembly ours = Find();
            if (ours == null) return;
            Type start = ours.GetType("NetworkSkins.Ours");
            if (start == null) return;
            try
            {
                start.GetMethod("Start").Invoke(null, null);
                _manager = ours.GetType("NetworkSkins.Skins.NetworkSkinManager").GetProperty("instance").GetValue(null, null);
                Sync();
            }
            catch (Exception e) { Mod.Fail("The names for other mods could not be started.", e); }
        }

        public static void Sync()
        {
            if (_manager == null) return;
            try { _manager.GetType().GetMethod("Take").Invoke(_manager, null); }
            catch (Exception e) { Mod.Log("The skins for other mods could not be updated. " + e.Message); }
        }

        public static void Applied(ushort id, bool segment)
        {
            if (_manager == null) return;
            try { _manager.GetType().GetMethod("Heard").Invoke(_manager, new object[] { id, segment }); }
            catch (Exception) { }
        }

        public static void Clear()
        {
            if (_manager == null) return;
            try { _manager.GetType().GetMethod("Clear").Invoke(_manager, null); }
            catch (Exception) { }
            _manager = null;
        }

        private static Assembly Find()
        {
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                if (a.GetName().Name == "NetworkSkins" && a.GetType("NetworkSkins.Ours") != null) return a;
            return null;
        }
    }

    /// <summary>Only our NetworkSkins.dll has this class.</summary>
    public static class CompatMark { }
}
