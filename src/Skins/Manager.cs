using System;
using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>The skins of the city that is open. Nothing here follows into the next city.</summary>
    public static class Manager
    {
        public static Look[] SegmentLooks;
        public static Look[] NodeLooks;
        public static readonly List<Look> Applied = new List<Look>();
        public static bool Ready, Held, CanWrite;
        public static string LoadError;
        public static CityRecord HeldRecord;
        private static readonly Dictionary<NetInfo, List<Part>> Active = new Dictionary<NetInfo, List<Part>>();
        private static byte[] Backup;
        private static bool BackedUp;

        public static void Open()
        {
            Close();
            SegmentLooks = new Look[NetManager.instance.m_segments.m_buffer.Length];
            NodeLooks = new Look[NetManager.instance.m_nodes.m_buffer.Length];
            Ready = true;
            CanWrite = false;
        }

        public static void Close()
        {
            if (SegmentLooks != null)
            {
                for (int i = 0; i < Applied.Count; i++) Applied[i].Destroy();
            }
            Applied.Clear();
            Active.Clear();
            Kinds.ForgetFamily();
            SegmentLooks = null;
            NodeLooks = null;
            Ready = false;
            Held = false;
            CanWrite = false;
            LoadError = null;
            HeldRecord = null;
            Backup = null;
            BackedUp = false;
            Compat.Clear();
        }

        public static void Load(byte[] current, byte[] legacy)
        {
            if (!Ready) Open();
            CityRecord city;
            if (current != null) city = Record.Read(current);
            else if (legacy != null) city = Record.ReadLegacy(legacy);
            else { CanWrite = true; Compat.Sync(); return; }
            if (city.Failed)
            {
                Held = true;
                CanWrite = false;
                LoadError = city.Error;
                HeldRecord = city;
                Mod.Log("The skins in this city could not be read. They stay as they are. " + city.Error);
                return;
            }
            Backup = current ?? legacy;
            ApplyRecord(city);
            CanWrite = true;
            Compat.Sync();
            Mod.Log(Applied.Count + " skins loaded.");
        }

        public static byte[] Save()
        {
            if (!CanWrite || SegmentLooks == null || NodeLooks == null) return null;
            CityRecord city = new CityRecord();
            city.Segments = new ushort[SegmentLooks.Length];
            city.Nodes = new ushort[NodeLooks.Length];
            Dictionary<Look, ushort> index = new Dictionary<Look, ushort>();
            for (int i = 0; i < Applied.Count; i++)
            {
                Look look = Applied[i];
                city.Skins.Add(look.Save());
                index[look] = (ushort)(i + 1);
            }
            if (SegmentLooks != null)
                for (int i = 0; i < SegmentLooks.Length && i < city.Segments.Length; i++)
                    if (SegmentLooks[i] != null && index.ContainsKey(SegmentLooks[i])) city.Segments[i] = index[SegmentLooks[i]];
            if (NodeLooks != null)
                for (int i = 0; i < NodeLooks.Length && i < city.Nodes.Length; i++)
                    if (NodeLooks[i] != null && index.ContainsKey(NodeLooks[i])) city.Nodes[i] = index[NodeLooks[i]];
            city.Segments = Record.Trim(city.Segments, Record.SegmentCount);
            city.Nodes = Record.Trim(city.Nodes, Record.NodeCount);
            if (!BackedUp && Backup != null)
            {
                try
                {
                    string folder = System.IO.Path.Combine(ColossalFramework.IO.DataLocation.localApplicationData, "CS1_Skins");
                    System.IO.Directory.CreateDirectory(folder);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, "last-old-skins.bin"), Backup);
                    BackedUp = true;
                }
                catch (Exception e) { Mod.Log("The old skin data could not be copied. " + e.Message); }
            }
            if (city.Skins.Count == 0) return new byte[0];
            return Record.Write(city);
        }

        public static Look Segment(ushort id)
        {
            if (SegmentLooks == null || id >= SegmentLooks.Length) return null;
            return SegmentLooks[id];
        }

        public static Look Node(ushort id)
        {
            if (NodeLooks == null || id >= NodeLooks.Length) return null;
            return NodeLooks[id];
        }

        public static void PutSegment(ushort id, Look look)
        {
            if (SegmentLooks == null || id >= SegmentLooks.Length) return;
            Look old = SegmentLooks[id];
            if (old == look) return;
            Add(look);
            SegmentLooks[id] = look;
            Drop(old);
            Compat.Applied(id, true);
            RefreshSegment(id);
        }

        public static void PutNode(ushort id, Look look)
        {
            if (NodeLooks == null || id >= NodeLooks.Length) return;
            Look old = NodeLooks[id];
            if (old == look) return;
            Add(look);
            NodeLooks[id] = look;
            Drop(old);
            Compat.Applied(id, false);
            if (NetManager.exists) Singleton<NetManager>.instance.UpdateNodeColors(id);
        }

        public static void ReleaseSegment(ushort id)
        {
            if (SegmentLooks == null || id >= SegmentLooks.Length) return;
            Look old = SegmentLooks[id];
            SegmentLooks[id] = null;
            Drop(old);
        }

        public static void ReleaseNode(ushort id)
        {
            if (NodeLooks == null || id >= NodeLooks.Length) return;
            Look old = NodeLooks[id];
            NodeLooks[id] = null;
            Drop(old);
        }

        public static void SetActive(NetInfo info, List<Part> parts)
        {
            if (info == null) return;
            NetInfo[] family = Kinds.Family(info);
            for (int i = 0; i < family.Length; i++)
            {
                if (parts == null || parts.Count == 0) Active.Remove(family[i]);
                else Active[family[i]] = Part.CopyList(parts);
            }
        }

        public static List<Part> ActiveOf(NetInfo info)
        {
            List<Part> parts;
            if (info != null && Active.TryGetValue(info, out parts)) return Part.CopyList(parts);
            if (info == null) return new List<Part>();
            NetInfo[] family = Kinds.Family(info);
            for (int i = 0; i < family.Length; i++)
                if (Active.TryGetValue(family[i], out parts)) return Part.CopyList(parts);
            return new List<Part>();
        }

        /// <summary>True when the look chosen for this road is not the look the segment already has.</summary>
        public static bool LookDiffers(ushort id)
        {
            if (!Ready || SegmentLooks == null || id == 0 || id >= SegmentLooks.Length || !NetManager.exists) return false;
            NetInfo info = Singleton<NetManager>.instance.m_segments.m_buffer[id].Info;
            List<Part> want = ActiveOf(info);
            Look have = SegmentLooks[id];
            List<Part> now = have != null ? have.Parts : new List<Part>();
            return !Part.SameList(want, now);
        }

        public static Look FindOrMake(NetInfo info, List<Part> parts)
        {
            if (info == null) return null;
            if (parts == null || parts.Count == 0) return null;
            for (int i = 0; i < Applied.Count; i++)
                if (Applied[i].Prefab == info && Part.SameList(Applied[i].Parts, parts)) return Applied[i];
            return Look.Build(info, parts);
        }

        public static void ApplyToSegment(ushort id, List<Part> parts)
        {
            if (!Ready || SegmentLooks == null) return;
            NetInfo info = Singleton<NetManager>.instance.m_segments.m_buffer[id].Info;
            Look look = FindOrMake(info, parts);
            PutSegment(id, look);
            SetActive(info, parts);
            ushort start = Singleton<NetManager>.instance.m_segments.m_buffer[id].m_startNode;
            ushort end = Singleton<NetManager>.instance.m_segments.m_buffer[id].m_endNode;
            SettleNode(start);
            SettleNode(end);
        }

        public static void SettleNode(ushort node)
        {
            if (node == 0 || NodeLooks == null) return;
            if (Applied.Count == 0)
            {
                if (node < NodeLooks.Length && NodeLooks[node] != null) PutNode(node, null);
                return;
            }
            NetManager net = Singleton<NetManager>.instance;
            Look best = null;
            float most = float.MinValue;
            uint newest = 0;
            for (int i = 0; i < 8; i++)
            {
                ushort s = net.m_nodes.m_buffer[node].GetSegment(i);
                if (s == 0) continue;
                NetInfo info = net.m_segments.m_buffer[s].Info;
                float weight = info.m_netAI.GetNodeInfoPriority(s, ref net.m_segments.m_buffer[s]);
                uint built = net.m_segments.m_buffer[s].m_buildIndex;
                if (weight > most || (weight == most && built > newest))
                {
                    best = SegmentLooks[s];
                    most = weight;
                    newest = built;
                }
            }
            PutNode(node, best);
        }

        public static void OnSegmentCreated(ushort id)
        {
            if (!Ready || id == 0) return;
            if (Controller.CopySkin != null) { PutSegment(id, Controller.CopySkin); return; }
            NetInfo info = Singleton<NetManager>.instance.m_segments.m_buffer[id].Info;
            List<Part> parts = ActiveOf(info);
            if (parts.Count == 0) return;
            PutSegment(id, FindOrMake(info, parts));
        }

        public static List<string> Missing()
        {
            Dictionary<string, int> counts = new Dictionary<string, int>();
            CountMissing(SegmentLooks, counts);
            List<string> lines = new List<string>();
            foreach (KeyValuePair<string, int> pair in counts)
                lines.Add(pair.Key + "  " + pair.Value + "  " + Where(pair.Key));
            lines.Sort(StringComparer.Ordinal);
            return lines;
        }

        public const string ActiveKey = "CS1_Skins_ACTIVE";

        public static byte[] SaveActive()
        {
            List<string> names = new List<string>();
            List<List<Part>> parts = new List<List<Part>>();
            foreach (KeyValuePair<NetInfo, List<Part>> pair in Active)
            {
                if (pair.Key == null || pair.Value == null || pair.Value.Count == 0) continue;
                names.Add(pair.Key.name);
                parts.Add(pair.Value);
            }
            if (names.Count == 0) return new byte[0];
            using (System.IO.MemoryStream stream = new System.IO.MemoryStream())
            using (System.IO.BinaryWriter writer = new System.IO.BinaryWriter(stream))
            {
                writer.Write(names.Count);
                for (int i = 0; i < names.Count; i++)
                {
                    writer.Write(names[i] ?? "");
                    byte[] data = Record.WriteParts(parts[i]);
                    writer.Write(data.Length);
                    writer.Write(data);
                }
                return stream.ToArray();
            }
        }

        public static void LoadActive(byte[] data)
        {
            if (data == null || data.Length == 0) return;
            try
            {
                using (System.IO.MemoryStream stream = new System.IO.MemoryStream(data))
                using (System.IO.BinaryReader reader = new System.IO.BinaryReader(stream))
                {
                    int count = reader.ReadInt32();
                    if (count < 0 || count > 4096) return;
                    for (int i = 0; i < count; i++)
                    {
                        string name = reader.ReadString();
                        int length = reader.ReadInt32();
                        if (length < 0 || length > 1000000) return;
                        byte[] parts = reader.ReadBytes(length);
                        NetInfo info = name.Length == 0 ? null : PrefabCollection<NetInfo>.FindLoaded(name);
                        if (info == null) continue;
                        SetActive(info, Record.ReadParts(parts));
                    }
                }
            }
            catch (Exception) { }
        }

        private static void CountMissing(Look[] looks, Dictionary<string, int> counts)
        {
            if (looks == null) return;
            for (int i = 0; i < looks.Length; i++)
            {
                Look look = looks[i];
                if (look == null) continue;
                NoteMissing(look, counts);
            }
        }

        private static void NoteMissing(Look look, Dictionary<string, int> counts)
        {
            List<Part> parts = look.Parts;
            HashSet<string> seen = new HashSet<string>();
            for (int p = 0; p < parts.Count; p++)
            {
                string name = parts[p].Name;
                if (name == null || !Gone(parts[p]) || !seen.Add(name)) continue;
                AddCount(counts, name);
            }
            if (look.MissingPrefab)
            {
                string prefab = look.Save().Prefab;
                if (prefab != null) AddCount(counts, prefab);
            }
        }

        private static bool Gone(Part part)
        {
            if (part.Kind == PartKind.Pillar) return PrefabCollection<BuildingInfo>.FindLoaded(part.Name) == null;
            if (part.Kind == PartKind.Light || part.Kind == PartKind.Catenary) return PrefabCollection<PropInfo>.FindLoaded(part.Name) == null;
            if (part.Kind == PartKind.Tree) return PrefabCollection<TreeInfo>.FindLoaded(part.Name) == null;
            return false;
        }

        private static void AddCount(Dictionary<string, int> counts, string name)
        {
            int n;
            counts.TryGetValue(name, out n);
            counts[name] = n + 1;
        }

        private static string Where(string name)
        {
            int dot = name.IndexOf('.');
            if (dot <= 0) return "";
            for (int i = 0; i < dot; i++) if (name[i] < '0' || name[i] > '9') return "";
            return "Workshop " + name.Substring(0, dot);
        }

        private static void ApplyRecord(CityRecord city)
        {
            Look[] made = new Look[city.Skins.Count];
            for (int i = 0; i < city.Skins.Count; i++)
            {
                SkinRecord skin = city.Skins[i];
                NetInfo prefab = skin.Prefab != null ? PrefabCollection<NetInfo>.FindLoaded(skin.Prefab) : null;
                Look look = Look.Build(prefab, skin.Parts);
                if (prefab == null) look.MissingPrefab = true;
                made[i] = look;
            }
            NetManager net = Singleton<NetManager>.instance;
            if (city.Segments != null)
            {
                int n = Math.Min(city.Segments.Length, SegmentLooks.Length);
                for (int i = 0; i < n; i++)
                {
                    ushort at = city.Segments[i];
                    if (at == 0 || at > made.Length) continue;
                    Look look = made[at - 1];
                    if (look == null) continue;
                    if ((net.m_segments.m_buffer[i].m_flags & NetSegment.Flags.Created) == NetSegment.Flags.None) continue;
                    if (look.Prefab != null && net.m_segments.m_buffer[i].Info != look.Prefab) continue;
                    SegmentLooks[i] = look;
                    Add(look);
                }
            }
            if (city.Nodes != null)
            {
                int n = Math.Min(city.Nodes.Length, NodeLooks.Length);
                for (int i = 0; i < n; i++)
                {
                    ushort at = city.Nodes[i];
                    if (at == 0 || at > made.Length) continue;
                    Look look = made[at - 1];
                    if (look == null) continue;
                    if ((net.m_nodes.m_buffer[i].m_flags & NetNode.Flags.Created) == NetNode.Flags.None) continue;
                    NodeLooks[i] = look;
                    Add(look);
                }
            }
            for (int i = 0; i < made.Length; i++)
                if (made[i] != null && made[i].UseCount == 0 && made[i].MissingPrefab)
                {
                    // Keep a missing network in the applied list so the next save still has its names.
                    Applied.Add(made[i]);
                }
                else if (made[i] != null && made[i].UseCount == 0) made[i].Destroy();
            RefreshColors();
        }

        /// <summary>Lets the game fill its map of colors again. It does so in the next frames.</summary>
        public static void RefreshColors()
        {
            if (!NetManager.exists) return;
            NetManager net = Singleton<NetManager>.instance;
            net.UpdateSegmentColors();
            net.UpdateNodeColors();
        }

        private static void Add(Look look)
        {
            if (look == null) return;
            if (look.UseCount == 0) Applied.Add(look);
            look.UseCount++;
        }

        private static void Drop(Look look)
        {
            if (look == null) return;
            look.UseCount--;
            if (look.UseCount <= 0)
            {
                Applied.Remove(look);
                look.Destroy();
            }
        }

        private static void RefreshSegment(ushort id)
        {
            if (!NetManager.exists) return;
            NetManager net = Singleton<NetManager>.instance;
            net.UpdateSegment(id);
            net.UpdateSegmentRenderer(id, true);
            net.UpdateSegmentColors(id);
            ushort start = net.m_segments.m_buffer[id].m_startNode;
            ushort end = net.m_segments.m_buffer[id].m_endNode;
            if (start != 0) { net.UpdateNode(start); net.UpdateNodeRenderer(start, true); }
            if (end != 0) { net.UpdateNode(end); net.UpdateNodeRenderer(end, true); }
        }
    }
}
