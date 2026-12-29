using System;
using System.Collections.Generic;

namespace CS1Skins
{
    /// <summary>The kinds of change a skin can hold. The numbers are the ones in the city's record.</summary>
    public static class PartKind
    {
        public const byte Surface = 1, Color = 2, Light = 3, Tree = 4, Pillar = 5, Catenary = 6, Decor = 7, Custom = 20;
    }

    /// <summary>One change on a skin. Names stay even when the asset is not loaded, so a save can write them back.</summary>
    public sealed class Part
    {
        public byte Kind;
        public int Number;
        public string Name;
        public float Distance;
        public byte R, G, B, A;
        public bool[] Flags;
        public string Custom;

        public Part Copy()
        {
            Part p = new Part();
            p.Kind = Kind;
            p.Number = Number;
            p.Name = Name;
            p.Distance = Distance;
            p.R = R; p.G = G; p.B = B; p.A = A;
            p.Custom = Custom;
            if (Flags != null)
            {
                p.Flags = new bool[Flags.Length];
                Array.Copy(Flags, p.Flags, Flags.Length);
            }
            return p;
        }

        public bool Same(Part other)
        {
            if (other == null || Kind != other.Kind || Number != other.Number || Name != other.Name) return false;
            if (Distance != other.Distance || R != other.R || G != other.G || B != other.B || A != other.A) return false;
            if (Custom != other.Custom) return false;
            if (Flags == null && other.Flags == null) return true;
            if (Flags == null || other.Flags == null || Flags.Length != other.Flags.Length) return false;
            for (int i = 0; i < Flags.Length; i++) if (Flags[i] != other.Flags[i]) return false;
            return true;
        }

        public static bool SameList(List<Part> a, List<Part> b)
        {
            if (a == null || b == null) return a == b;
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (!a[i].Same(b[i])) return false;
            return true;
        }

        public static List<Part> CopyList(List<Part> from)
        {
            List<Part> to = new List<Part>();
            if (from == null) return to;
            for (int i = 0; i < from.Count; i++) to.Add(from[i].Copy());
            return to;
        }

        public static Part SurfaceOf(byte ground) { Part p = new Part(); p.Kind = PartKind.Surface; p.Number = ground; return p; }
        public static Part ColorOf(byte r, byte g, byte b, byte a) { Part p = new Part(); p.Kind = PartKind.Color; p.R = r; p.G = g; p.B = b; p.A = a; return p; }
        public static Part LightOf(string name, float distance) { Part p = new Part(); p.Kind = PartKind.Light; p.Name = name; p.Distance = distance; return p; }
        public static Part TreeOf(int lane, string name, float distance) { Part p = new Part(); p.Kind = PartKind.Tree; p.Number = lane; p.Name = name; p.Distance = distance; return p; }
        public static Part PillarOf(int type, string name) { Part p = new Part(); p.Kind = PartKind.Pillar; p.Number = type; p.Name = name; return p; }
        public static Part CatenaryOf(string name) { Part p = new Part(); p.Kind = PartKind.Catenary; p.Name = name; return p; }
        public static Part DecorOf(bool[] flags) { Part p = new Part(); p.Kind = PartKind.Decor; p.Flags = flags; return p; }
        public static Part CustomOf(string text) { Part p = new Part(); p.Kind = PartKind.Custom; p.Custom = text; return p; }
    }

    /// <summary>One saved skin: the network name and the changes on it.</summary>
    public sealed class SkinRecord
    {
        public string Prefab;
        public List<Part> Parts = new List<Part>();
    }

    /// <summary>Everything Network Skins stored in a city.</summary>
    public sealed class CityRecord
    {
        public List<SkinRecord> Skins = new List<SkinRecord>();
        public ushort[] Segments;
        public ushort[] Nodes;
        public bool FromLegacy;
        public bool Failed;
        public string Error;
    }
}
