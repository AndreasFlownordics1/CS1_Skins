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
        // As long as the game's own lists are. Another mod can have made them longer, and then the looks follow along.
        public const int SegmentCount = 36864;
        public const int NodeCount = 32768;

        /// <summary>The looks of the roads as they are written. The list is as long as the game's own, and only longer when a road beyond that has a look, so that the city can be read by Network Skins too.</summary>
        public static ushort[] Trim(ushort[] all, int least)
        {
            int length = all.Length;
            while (length > least && all[length - 1] == 0) length--;
            if (length != all.Length) Array.Resize(ref all, length);
            return all;
        }
        // The version of the data, and two marks that say a new object of a new class comes.
        private const int NamePlace = 6;

        // The game writes the name of the class in front of the data, and looks for a class with that name when it reads. So the names are
        // those of Network Skins: its cities can be read here, and it can read ours.
        private const string OldFile = ", NetworkSkins, Version=1.3.9594.36333, Culture=neutral, PublicKeyToken=null";
        public const string CityName = "NetworkSkins.Skins.Serialization.NetworkSkinDataContainer" + OldFile;
        public const string PartsName = "NetworkSkins.Skins.Serialization.ModifierDataSerializer+Data" + OldFile;

        private static readonly string[] CityNames = { "NetworkSkins.Skins.Serialization.NetworkSkinDataContainer,", "CS1Skins.Record+Container," };
        private static readonly string[] PartsNames = { "NetworkSkins.Skins.Serialization.ModifierDataSerializer+Data,", "CS1Skins.Record+PartBox," };
        private static readonly string[] LegacyNames = { "NetworkSkins.Data.SegmentData," };

        /// <summary>Gives the data the name of our class. What comes after the comma is a file and its version, and they can be any.</summary>
        private static MemoryStream Ours(byte[] data, int at, string[] known, Type type)
        {
            int after;
            string name = NameAt(data, at, out after);
            for (int i = 0; i < known.Length; i++)
                if (name.StartsWith(known[i], StringComparison.Ordinal)) return new MemoryStream(Named(data, at, type.AssemblyQualifiedName));
            throw new InvalidDataException("It is kept as " + name);
        }

        /// <summary>Each letter is kept as the step from the one before. The first bit says that a letter takes one byte and not two.</summary>
        private static string NameAt(byte[] data, int at, out int after)
        {
            if (data.Length < at + 3) throw new InvalidDataException("It is too short.");
            bool small = (data[at] & 0x80) != 0;
            int length = (data[at] & 0x7F) << 16 | data[at + 1] << 8 | data[at + 2];
            after = at + 3 + (small ? length : 2 * length);
            if (after > data.Length) throw new InvalidDataException("It is too short.");
            char[] name = new char[length];
            int last = 0x80;
            for (int i = 0; i < length; i++)
            {
                last = small ? last + data[at + 3 + i] & 0xFF : last + (data[at + 3 + 2 * i] << 8 | data[at + 4 + 2 * i]) & 0xFFFF;
                name[i] = (char)last;
            }
            return new string(name);
        }

        private static byte[] Named(byte[] data, int at, string to)
        {
            int after;
            NameAt(data, at, out after);
            using (MemoryStream stream = new MemoryStream())
            {
                stream.Write(data, 0, at);
                stream.WriteByte((byte)(0x80 | to.Length >> 16));
                stream.WriteByte((byte)(to.Length >> 8));
                stream.WriteByte((byte)to.Length);
                int last = 0x80;
                for (int i = 0; i < to.Length; i++)
                {
                    stream.WriteByte((byte)(to[i] - last));
                    last = to[i];
                }
                stream.Write(data, after, data.Length - after);
                return stream.ToArray();
            }
        }

        public static byte[] Write(CityRecord city)
        {
            Container box = new Container();
            box.City = city;
            using (MemoryStream stream = new MemoryStream())
            {
                DataSerializer.Serialize(stream, DataSerializer.Mode.Memory, 2u, box);
                return Named(stream.ToArray(), NamePlace, CityName);
            }
        }

        public static CityRecord Read(byte[] data)
        {
            CityRecord city = new CityRecord();
            if (data == null) return city;
            try
            {
                Container box;
                using (MemoryStream stream = Ours(data, NamePlace, CityNames, typeof(Container)))
                    box = DataSerializer.Deserialize<Container>(stream, DataSerializer.Mode.Memory, delegate { return typeof(Container); });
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
                return Named(stream.ToArray(), NamePlace, PartsName);
            }
        }

        public static List<Part> ReadParts(byte[] data)
        {
            if (data == null) return new List<Part>();
            using (MemoryStream stream = Ours(data, NamePlace, PartsNames, typeof(PartBox)))
            {
                PartBox box = DataSerializer.Deserialize<PartBox>(stream, DataSerializer.Mode.Memory, delegate { return typeof(PartBox); });
                return box.Parts ?? new List<Part>();
            }
        }

        public static CityRecord ReadLegacy(byte[] data)
        {
            CityRecord city = new CityRecord();
            city.FromLegacy = true;
            city.Segments = new ushort[0];
            city.Nodes = new ushort[0];
            if (data == null) return city;
            try
            {
                LegacyRow[] rows;
                // A list: the version, how many, and an empty mark for each segment without a look. The name stands at the first one with a look.
                int first = 7;
                while (first < data.Length && data[first] == 255) first++;
                if (first >= data.Length) return city;
                using (MemoryStream stream = Ours(data, first + 2, LegacyNames, typeof(LegacyRow)))
                    rows = DataSerializer.DeserializeArray<LegacyRow>(stream, DataSerializer.Mode.Memory, delegate { return typeof(LegacyRow); });
                int n = rows.Length;
                city.Segments = new ushort[n];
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
                ushort[] segments = City.Segments ?? new ushort[0];
                s.WriteInt32(segments.Length);
                for (int i = 0; i < segments.Length; i++) s.WriteUInt16(segments[i]);
                ushort[] nodes = City.Nodes ?? new ushort[0];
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
