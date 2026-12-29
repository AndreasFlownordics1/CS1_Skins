using System.Collections.Generic;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>A skin ready to draw: cloned lanes, pillars and the rest, built from the saved parts.</summary>
    public sealed class Look
    {
        public NetInfo Prefab;
        public List<Part> Parts;
        public NetInfo.Lane[] Lanes;
        public NetInfo.Segment[] Segments;
        public BuildingInfo BridgePillar, BridgePillar2, BridgePillar3, MiddlePillar;
        public BuildingInfo[] BridgePillars;
        public bool Pavement, Gravel, Ruined, Clip, HasWires, HideNodeMarks;
        public Color Color;
        public string Custom;
        public int UseCount;
        public bool MissingPrefab;

        public static Look Build(NetInfo prefab, List<Part> parts)
        {
            Look look = new Look();
            look.Prefab = prefab;
            look.Parts = Part.CopyList(parts);
            look.MissingPrefab = prefab == null;
            if (prefab == null) return look;
            look.BridgePillar = Kinds.BridgePillar(prefab);
            look.MiddlePillar = Kinds.MiddlePillar(prefab);
            MonorailTrackAI mono = prefab.m_netAI as MonorailTrackAI;
            if (mono != null) { look.BridgePillar2 = mono.m_bridgePillarInfo2; look.BridgePillar3 = mono.m_bridgePillarInfo3; }
            PedestrianBridgeAI walk = prefab.m_netAI as PedestrianBridgeAI;
            if (walk != null) look.BridgePillars = walk.m_bridgePillarInfos;
            look.Pavement = prefab.m_createPavement;
            look.Gravel = prefab.m_createGravel;
            look.Ruined = prefab.m_createRuining;
            look.Clip = prefab.m_clipTerrain;
            look.Color = prefab.m_color;
            if (prefab.m_lanes != null)
            {
                look.Lanes = new NetInfo.Lane[prefab.m_lanes.Length];
                for (int i = 0; i < prefab.m_lanes.Length; i++) look.Lanes[i] = prefab.m_lanes[i];
            }
            if (prefab.m_segments != null)
            {
                look.Segments = new NetInfo.Segment[prefab.m_segments.Length];
                for (int i = 0; i < prefab.m_segments.Length; i++) look.Segments[i] = prefab.m_segments[i];
            }
            look.HasWires = true;
            look.CountWires();
            for (int i = 0; i < look.Parts.Count; i++) look.Apply(look.Parts[i]);
            return look;
        }

        public void Destroy()
        {
            if (Lanes == null) return;
            for (int i = 0; i < Lanes.Length; i++)
            {
                if (Lanes[i] is SkinLane && Lanes[i].m_laneProps != null)
                {
                    Object.Destroy(Lanes[i].m_laneProps);
                    Lanes[i].m_laneProps = null;
                }
            }
        }

        public SkinRecord Save()
        {
            SkinRecord skin = new SkinRecord();
            skin.Prefab = Prefab != null ? Prefab.name : null;
            skin.Parts = Part.CopyList(Parts);
            return skin;
        }

        private void Apply(Part part)
        {
            switch (part.Kind)
            {
                case PartKind.Surface: ApplySurface(part); break;
                case PartKind.Color: Color = new Color32(part.R, part.G, part.B, part.A); break;
                case PartKind.Light: ApplyLight(part); break;
                case PartKind.Tree: ApplyTree(part); break;
                case PartKind.Pillar: ApplyPillar(part); break;
                case PartKind.Catenary: ApplyCatenary(part); break;
                case PartKind.Decor: ApplyDecor(part); break;
                case PartKind.Custom: Custom = part.Custom; break;
            }
        }

        private void ApplySurface(Part part)
        {
            Pavement = part.Number == 1;
            Gravel = part.Number == 2;
            Ruined = part.Number == 3;
            if (part.Number == 0) { Pavement = false; Gravel = false; Ruined = false; }
        }

        private void ApplyPillar(Part part)
        {
            BuildingInfo pillar = FindBuilding(part.Name);
            if (part.Number == 0) BridgePillar = pillar;
            else MiddlePillar = pillar;
            BridgePillar2 = null;
            BridgePillar3 = null;
            BridgePillars = null;
        }

        private void ApplyLight(Part part)
        {
            PropInfo light = FindProp(part.Name);
            WalkProps(delegate(int lane, int index, NetLaneProps.Prop prop)
            {
                if (!Kinds.IsLight(prop.m_finalProp)) return false;
                if (light == null) { RemoveProp(lane, index); return true; }
                ChangeProp(lane, index, delegate(NetLaneProps.Prop copy)
                {
                    copy.m_prop = light;
                    copy.m_finalProp = light;
                    copy.m_repeatDistance = part.Distance < 2f ? 2f : part.Distance;
                });
                return false;
            });
        }

        private void ApplyTree(Part part)
        {
            TreeInfo tree = FindTree(part.Name);
            WalkProps(delegate(int lane, int index, NetLaneProps.Prop prop)
            {
                if (!Kinds.LaneSide(Lanes[lane], part.Number) || !Kinds.IsTree(prop)) return false;
                if (tree == null) { RemoveProp(lane, index); return true; }
                ChangeProp(lane, index, delegate(NetLaneProps.Prop copy)
                {
                    copy.m_tree = tree;
                    copy.m_finalTree = tree;
                    copy.m_repeatDistance = part.Distance < 2f ? 2f : part.Distance;
                });
                return false;
            });
        }

        private void ApplyCatenary(Part part)
        {
            PropInfo wire = FindProp(part.Name);
            if (wire == null)
            {
                WalkProps(delegate(int lane, int index, NetLaneProps.Prop prop)
                {
                    if (!Kinds.IsCatenary(prop.m_finalProp)) return false;
                    RemoveProp(lane, index);
                    return true;
                });
                RemoveWires();
                return;
            }
            WalkProps(delegate(int lane, int index, NetLaneProps.Prop prop)
            {
                if (!Kinds.IsCatenary(prop.m_finalProp)) return false;
                ChangeProp(lane, index, delegate(NetLaneProps.Prop copy)
                {
                    copy.m_prop = wire;
                    copy.m_finalProp = wire;
                });
                return false;
            });
        }

        private void ApplyDecor(Part part)
        {
            bool[] flags = part.Flags ?? new bool[7];
            HideNodeMarks = flags.Length > 0 && flags[0];
            WalkProps(delegate(int lane, int index, NetLaneProps.Prop prop)
            {
                PropInfo p = prop.m_finalProp;
                bool hide = (flags.Length > 1 && flags[1] && Kinds.IsArrow(p))
                    || (flags.Length > 2 && flags[2] && Kinds.IsSign(p))
                    || (flags.Length > 3 && flags[3] && Kinds.IsDecor(prop))
                    || (flags.Length > 4 && flags[4] && Kinds.IsStop(prop))
                    || (flags.Length > 5 && flags[5] && Kinds.IsTrafficLight(p))
                    || (flags.Length > 6 && flags[6] && Kinds.IsCrossing(p));
                if (!hide) return false;
                RemoveProp(lane, index);
                return true;
            });
        }

        private delegate bool PropWork(int lane, int index, NetLaneProps.Prop prop);

        private void WalkProps(PropWork work)
        {
            if (Lanes == null) return;
            for (int lane = 0; lane < Lanes.Length; lane++)
            {
                if (Lanes[lane] == null || Lanes[lane].m_laneProps == null || Lanes[lane].m_laneProps.m_props == null) continue;
                for (int i = Lanes[lane].m_laneProps.m_props.Length - 1; i >= 0; i--)
                {
                    NetLaneProps.Prop prop = Lanes[lane].m_laneProps.m_props[i];
                    if (prop == null) continue;
                    work(lane, i, prop);
                }
            }
        }

        private void ChangeProp(int lane, int index, PropEdit edit)
        {
            OwnLane(lane);
            edit(Lanes[lane].m_laneProps.m_props[index]);
        }

        private delegate void PropEdit(NetLaneProps.Prop prop);

        private void RemoveProp(int lane, int index)
        {
            OwnLane(lane);
            List<NetLaneProps.Prop> list = new List<NetLaneProps.Prop>(Lanes[lane].m_laneProps.m_props);
            list.RemoveAt(index);
            Lanes[lane].m_laneProps.m_props = list.ToArray();
        }

        private void OwnLane(int lane)
        {
            if (Lanes[lane] is SkinLane) return;
            Lanes[lane] = new SkinLane(Lanes[lane]);
        }

        private void RemoveWires()
        {
            if (Segments == null) return;
            List<NetInfo.Segment> keep = new List<NetInfo.Segment>();
            for (int i = 0; i < Segments.Length; i++)
                if (!Kinds.IsWire(Segments[i])) keep.Add(Segments[i]);
            Segments = keep.ToArray();
            HasWires = false;
        }

        private void CountWires()
        {
            HasWires = false;
            if (Segments == null) return;
            for (int i = 0; i < Segments.Length; i++) if (Kinds.IsWire(Segments[i])) { HasWires = true; return; }
        }

        private static BuildingInfo FindBuilding(string name)
        {
            if (name == null) return null;
            return PrefabCollection<BuildingInfo>.FindLoaded(name);
        }

        private static PropInfo FindProp(string name)
        {
            if (name == null) return null;
            return PrefabCollection<PropInfo>.FindLoaded(name);
        }

        private static TreeInfo FindTree(string name)
        {
            if (name == null) return null;
            return PrefabCollection<TreeInfo>.FindLoaded(name);
        }
    }

    /// <summary>A lane whose props belong to one skin.</summary>
    public sealed class SkinLane : NetInfo.Lane
    {
        public SkinLane(NetInfo.Lane from)
        {
            CopyFields(this, from);
            if (from.m_laneProps != null)
            {
                m_laneProps = Object.Instantiate(from.m_laneProps);
                m_laneProps.m_props = new NetLaneProps.Prop[from.m_laneProps.m_props.Length];
                for (int i = 0; i < from.m_laneProps.m_props.Length; i++)
                    m_laneProps.m_props[i] = CopyProp(from.m_laneProps.m_props[i]);
            }
        }

        private static NetLaneProps.Prop CopyProp(NetLaneProps.Prop from)
        {
            if (from == null) return null;
            NetLaneProps.Prop copy = new NetLaneProps.Prop();
            CopyFields(copy, from);
            return copy;
        }

        private static void CopyFields(object to, object from)
        {
            System.Reflection.FieldInfo[] fields = from.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            for (int i = 0; i < fields.Length; i++) fields[i].SetValue(to, fields[i].GetValue(from));
        }
    }
}
