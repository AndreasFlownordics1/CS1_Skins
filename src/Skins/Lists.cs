using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>The pillars, lights and other things the player can pick.</summary>
    public static class Lists
    {
        private static List<BuildingInfo> _pillars;
        private static List<PropInfo> _lights;
        private static List<TreeInfo> _trees;
        private static List<PropInfo> _wires;

        public static void Forget()
        {
            _pillars = null;
            _lights = null;
            _trees = null;
            _wires = null;
            Kinds.ForgetFamily();
        }

        public static List<BuildingInfo> Pillars()
        {
            if (_pillars != null) return _pillars;
            HashSet<BuildingInfo> set = new HashSet<BuildingInfo>();
            int n = PrefabCollection<NetInfo>.LoadedCount();
            for (uint i = 0; i < n; i++)
            {
                NetInfo info = PrefabCollection<NetInfo>.GetLoaded(i);
                if (info == null) continue;
                Add(set, Kinds.BridgePillar(info));
                Add(set, Kinds.MiddlePillar(info));
                MonorailTrackAI mono = info.m_netAI as MonorailTrackAI;
                if (mono != null) { Add(set, mono.m_bridgePillarInfo2); Add(set, mono.m_bridgePillarInfo3); }
                PedestrianBridgeAI walk = info.m_netAI as PedestrianBridgeAI;
                if (walk != null && walk.m_bridgePillarInfos != null)
                    for (int p = 0; p < walk.m_bridgePillarInfos.Length; p++) Add(set, walk.m_bridgePillarInfos[p]);
            }
            int b = PrefabCollection<BuildingInfo>.LoadedCount();
            for (uint i = 0; i < b; i++)
            {
                BuildingInfo building = PrefabCollection<BuildingInfo>.GetLoaded(i);
                if (building == null || building.m_buildingAI == null) continue;
                if (building.m_buildingAI.GetType() != typeof(BuildingAI)) continue;
                if (building.name.StartsWith("816260433")) set.Add(building);
            }
            List<BuildingInfo> list = new List<BuildingInfo>(set);
            list.Sort(delegate(BuildingInfo a, BuildingInfo c) { return string.Compare(Title(a), Title(c), StringComparison.Ordinal); });
            _pillars = list;
            return list;
        }

        public static List<PropInfo> Lights()
        {
            if (_lights != null) return _lights;
            List<PropInfo> list = new List<PropInfo>();
            int n = PrefabCollection<PropInfo>.LoadedCount();
            for (uint i = 0; i < n; i++)
            {
                PropInfo prop = PrefabCollection<PropInfo>.GetLoaded(i);
                if (Kinds.IsLight(prop)) list.Add(prop);
            }
            list.Sort(delegate(PropInfo a, PropInfo c) { return string.Compare(Title(a), Title(c), StringComparison.Ordinal); });
            _lights = list;
            return list;
        }

        public static List<TreeInfo> Trees()
        {
            if (_trees != null) return _trees;
            List<TreeInfo> list = new List<TreeInfo>();
            int n = PrefabCollection<TreeInfo>.LoadedCount();
            for (uint i = 0; i < n; i++)
            {
                TreeInfo tree = PrefabCollection<TreeInfo>.GetLoaded(i);
                if (tree != null) list.Add(tree);
            }
            list.Sort(delegate(TreeInfo a, TreeInfo c) { return string.Compare(Title(a), Title(c), StringComparison.Ordinal); });
            _trees = list;
            return list;
        }

        public static List<PropInfo> Catenaries()
        {
            if (_wires != null) return _wires;
            List<PropInfo> list = new List<PropInfo>();
            int n = PrefabCollection<PropInfo>.LoadedCount();
            for (uint i = 0; i < n; i++)
            {
                PropInfo prop = PrefabCollection<PropInfo>.GetLoaded(i);
                if (Kinds.IsCatenary(prop)) list.Add(prop);
            }
            list.Sort(delegate(PropInfo a, PropInfo c) { return string.Compare(Title(a), Title(c), StringComparison.Ordinal); });
            _wires = list;
            return list;
        }

        public static bool HasPicture(PrefabInfo info)
        {
            return info != null && info.m_Atlas != null && !string.IsNullOrEmpty(info.m_Thumbnail) && info.m_Atlas[info.m_Thumbnail] != null;
        }

        public static string Title(PrefabInfo info)
        {
            if (info == null) return "";
            string title = info.GetUncheckedLocalizedTitle();
            int dot = title.IndexOf('.');
            if (dot >= 0) title = title.Substring(dot + 1);
            // The ending of the file name says nothing to the player and takes room.
            if (title.EndsWith("Data")) title = title.Substring(0, title.Length - 4).TrimEnd(' ', '_');
            return title.Length == 0 ? info.name : title;
        }

        private static void Add(HashSet<BuildingInfo> set, BuildingInfo building)
        {
            if (building != null) set.Add(building);
        }
    }
}
