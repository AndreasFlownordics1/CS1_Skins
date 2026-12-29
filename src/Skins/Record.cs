using System;
using System.Collections.Generic;
using System.IO;
using ColossalFramework.IO;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>Reads and writes the Network Skins record, so a city can go back to the old mod.</summary>
    public static class Record
    {
        public const string CurrentKey = "NetworkSkins_APPLIED_SKINS";
        public const string LegacyKey = "NetworkSkins_SEGMENTS";
        public const int SegmentCount = 36864;
        public const int NodeCount = 32768;

        public static byte[] Write(CityRecord city)
        {
            Container box = new Container();
            box.City = city;
            using (MemoryStream stream = new MemoryStream())
            {
                DataSerializer.Serialize(stream, DataSerializer.Mode.Memory, 2u, box);
                return stream.ToArray();
            }
        }

        public static CityRecord Read(byte[] data)
        {
            CityRecord city = new CityRecord();
            if (data == null) return city;
            try
            {
                Container box;
                using (MemoryStream stream = new MemoryStream(data))
                    box = DataSerializer.Deserialize<Container>(stream, DataSerializer.Mode.Memory);
                return box.City ?? city;
            }
            catch (Exception e)
            {
                city.Failed = true;
                city.Error = e.Message;
                return city;
            }
        }

        public static byte[] WriteParts(List<Part> parts)
        {
            PartBox box = new PartBox();
            box.Parts = parts ?? new List<Part>();
            using (MemoryStream stream = new MemoryStream())
            {
                DataSerializer.Serialize(stream, DataSerializer.Mode.Memory, 2u, box);
                return stream.ToArray();
            }
        }

        public static List<Part> ReadParts(byte[] data)
        {
            if (data == null) return new List<Part>();
            using (MemoryStream stream = new MemoryStream(data))
            {
                PartBox box = DataSerializer.Deserialize<PartBox>(stream, DataSerializer.Mode.Memory);
                return box.Parts ?? new List<Part>();
            }
        }

        public static CityRecord ReadLegacy(byte[] data)
        {
            CityRecord city = new CityRecord();
            city.FromLegacy = true;
            city.Segments = new ushort[SegmentCount];
            city.Nodes = new ushort[NodeCount];
            if (data == null) return city;
            try
            {
                LegacyRow[] rows;
                using (MemoryStream stream = new MemoryStream(data))
                    rows = DataSerializer.DeserializeArray<LegacyRow>(stream, DataSerializer.Mode.Memory);
                int n = Math.Min(rows.Length, SegmentCount);
                for (int i = 0; i < n; i++)
                {
                    LegacyRow row = rows[i];
                    if (row == null) continue;
                    SkinRecord skin = row.ToSkin();
                    if (skin.Parts.Count == 0) continue;
                    city.Skins.Add(skin);
                    city.Segments[i] = (ushort)city.Skins.Count;
                }
                return city;
            }
            catch (Exception e)
            {
                city.Failed = true;
                city.Error = e.Message;
                return city;
            }
        }

        public class Container : IDataContainer
        {
            public CityRecord City = new CityRecord();

            public void Serialize(DataSerializer s)
            {
                List<SkinRecord> skins = City.Skins;
                s.WriteInt32(skins.Count);
                for (int i = 0; i < skins.Count; i++) WriteSkin(s, skins[i]);
                ushort[] segments = City.Segments ?? new ushort[SegmentCount];
                s.WriteInt32(segments.Length);
                for (int i = 0; i < segments.Length; i++) s.WriteUInt16(segments[i]);
                ushort[] nodes = City.Nodes ?? new ushort[NodeCount];
                s.WriteInt32(nodes.Length);
                for (int i = 0; i < nodes.Length; i++) s.WriteUInt16(nodes[i]);
            }

            public void Deserialize(DataSerializer s)
            {
                City = new CityRecord();
                int count = s.ReadInt32();
                for (int i = 0; i < count; i++) City.Skins.Add(ReadSkin(s));
                int segments = s.ReadInt32();
                City.Segments = new ushort[segments];
                for (int i = 0; i < segments; i++) City.Segments[i] = (ushort)s.ReadUInt16();
                int nodes = s.ReadInt32();
                City.Nodes = new ushort[nodes];
                for (int i = 0; i < nodes; i++) City.Nodes[i] = (ushort)s.ReadUInt16();
            }

            public void AfterDeserialize(DataSerializer s) { }
        }

        public class PartBox : IDataContainer
        {
            public List<Part> Parts = new List<Part>();

            public void Serialize(DataSerializer s)
            {
                s.WriteInt32(Parts.Count);
                for (int i = 0; i < Parts.Count; i++) WritePart(s, Parts[i]);
            }

            public void Deserialize(DataSerializer s)
            {
                Parts = new List<Part>();
                int count = s.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    Part part = ReadPart(s);
                    if (part != null) Parts.Add(part);
                }
            }

            public void AfterDeserialize(DataSerializer s) { }
        }

        public class LegacyRow : IDataContainer
        {
            public int Features;
            public string TreeLeft, TreeMiddle, TreeRight, StreetLight;
            public Vector4 Distances;

            public void Serialize(DataSerializer s)
            {
                s.WriteInt32(Features);
                if ((Features & 1) != 0) s.WriteSharedString(TreeLeft);
                if ((Features & 2) != 0) s.WriteSharedString(TreeMiddle);
                if ((Features & 4) != 0) s.WriteSharedString(TreeRight);
                if ((Features & 8) != 0) s.WriteSharedString(StreetLight);
                if ((Features & 32) != 0) s.WriteVector4(Distances);
            }

            public void Deserialize(DataSerializer s)
            {
                Features = s.ReadInt32();
                if ((Features & 1) != 0) TreeLeft = s.ReadSharedString();
                if ((Features & 2) != 0) TreeMiddle = s.ReadSharedString();
                if ((Features & 4) != 0) TreeRight = s.ReadSharedString();
                if ((Features & 8) != 0) StreetLight = s.ReadSharedString();
                if ((Features & 32) != 0) Distances = s.ReadVector4();
            }

            public void AfterDeserialize(DataSerializer s) { }

            public SkinRecord ToSkin()
            {
                SkinRecord skin = new SkinRecord();
                bool distances = (Features & 32) != 0;
                if ((Features & 8) != 0) skin.Parts.Add(Part.LightOf(StreetLight, distances ? Distances.w : 40f));
                if ((Features & 1) != 0) skin.Parts.Add(Part.TreeOf(0, TreeLeft, distances ? Distances.x : 20f));
                if ((Features & 2) != 0) skin.Parts.Add(Part.TreeOf(1, TreeMiddle, distances ? Distances.y : 20f));
                if ((Features & 4) != 0) skin.Parts.Add(Part.TreeOf(2, TreeRight, distances ? Distances.z : 20f));
                return skin;
            }
        }

        private static void WriteSkin(DataSerializer s, SkinRecord skin)
        {
            s.WriteUniqueString(skin.Prefab);
            s.WriteInt32(skin.Parts.Count);
            for (int i = 0; i < skin.Parts.Count; i++) WritePart(s, skin.Parts[i]);
        }

        private static SkinRecord ReadSkin(DataSerializer s)
        {
            SkinRecord skin = new SkinRecord();
            skin.Prefab = s.ReadUniqueString();
            int count = s.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                Part part = ReadPart(s);
                if (part != null) skin.Parts.Add(part);
            }
            return skin;
        }

        private static void WritePart(DataSerializer s, Part part)
        {
            s.WriteUInt8(part.Kind);
            switch (part.Kind)
            {
                case PartKind.Surface:
                    s.WriteUInt8((uint)part.Number);
                    break;
                case PartKind.Color:
                    s.WriteUInt8(part.R); s.WriteUInt8(part.G); s.WriteUInt8(part.B); s.WriteUInt8(part.A);
                    break;
                case PartKind.Light:
                    s.WriteUniqueString(part.Name);
                    s.WriteFloat(part.Distance);
                    break;
                case PartKind.Tree:
                    s.WriteInt32(part.Number);
                    s.WriteUniqueString(part.Name);
                    s.WriteFloat(part.Distance);
                    break;
                case PartKind.Pillar:
                    s.WriteInt32(part.Number);
                    s.WriteUniqueString(part.Name);
                    break;
                case PartKind.Catenary:
                    s.WriteUniqueString(part.Name);
                    break;
                case PartKind.Decor:
                    bool[] flags = part.Flags ?? new bool[7];
                    for (int i = 0; i < 7; i++) s.WriteBool(i < flags.Length && flags[i]);
                    break;
                case PartKind.Custom:
                    s.WriteUniqueString(part.Custom);
                    break;
            }
        }

        private static Part ReadPart(DataSerializer s)
        {
            byte kind = (byte)s.ReadUInt8();
            switch (kind)
            {
                case PartKind.Surface:
                    return Part.SurfaceOf((byte)s.ReadUInt8());
                case PartKind.Color:
                    return Part.ColorOf((byte)s.ReadUInt8(), (byte)s.ReadUInt8(), (byte)s.ReadUInt8(), (byte)s.ReadUInt8());
                case PartKind.Light:
                    return Part.LightOf(s.ReadUniqueString(), s.ReadFloat());
                case PartKind.Tree:
                    return Part.TreeOf(s.ReadInt32(), s.ReadUniqueString(), s.ReadFloat());
                case PartKind.Pillar:
                    return Part.PillarOf(s.ReadInt32(), s.ReadUniqueString());
                case PartKind.Catenary:
                    return Part.CatenaryOf(s.ReadUniqueString());
                case PartKind.Decor:
                    bool[] flags = new bool[7];
                    flags[0] = s.ReadBool();
                    if (s.version >= 1)
                    {
                        flags[1] = s.ReadBool();
                        flags[2] = s.ReadBool();
                        flags[3] = s.ReadBool();
                        flags[4] = s.ReadBool();
                        flags[5] = s.ReadBool();
                    }
                    if (s.version >= 2) flags[6] = s.ReadBool();
                    return Part.DecorOf(flags);
                case PartKind.Custom:
                    return Part.CustomOf(s.ReadUniqueString());
                default:
                    return null;
            }
        }
    }
}
