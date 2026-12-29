using System.Collections.Generic;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>Tells lights, trees, wires and decoration apart on a network.</summary>
    public static class Kinds
    {
        public static bool IsLight(PropInfo prop)
        {
            if (prop == null || prop.m_class == null) return false;
            string name = prop.name.ToLower();
            if (name.Contains("taxiway") || name.Contains("runway") || name.StartsWith("1523608557")) return false;
            if (prop.m_material != null && prop.m_material.shader != null && prop.m_material.shader.name == "Custom/Props/Prop/TrafficLight") return false;
            bool named = (int)prop.m_class.m_service == 9 || (int)prop.m_class.m_subService == 14
                || name.Contains("streetlamp") || name.Contains("streetlight") || name.Contains("lantern") || name.Contains("street light");
            if (!named || prop.m_effects == null) return false;
            for (int i = 0; i < prop.m_effects.Length; i++)
                if (prop.m_effects[i].m_effect is LightEffect) return true;
            return false;
        }

        public static bool IsTree(NetLaneProps.Prop prop)
        {
            return prop != null && prop.m_tree != null;
        }

        public static bool IsCatenary(PropInfo prop)
        {
            if (prop == null) return false;
            string name = prop.name;
            string lower = name.ToLower();
            return lower.Contains("catenary") || lower.Contains("powerline") || lower.Contains("tram pole")
                || lower.Contains("cat1") || lower.Contains("cat2") || lower.Contains("cat4");
        }

        public static bool IsWire(NetInfo.Segment segment)
        {
            return segment != null && segment.m_material != null && segment.m_material.shader != null
                && segment.m_material.shader.name == "Custom/Net/Electricity";
        }

        public static bool IsArrow(PropInfo prop)
        {
            return Named(prop, "arrow");
        }

        public static bool IsSign(PropInfo prop)
        {
            return Named(prop, "sign") || Named(prop, "speed limit");
        }

        public static bool IsTrafficLight(PropInfo prop)
        {
            if (prop == null) return false;
            if (prop.m_material != null && prop.m_material.shader != null && prop.m_material.shader.name == "Custom/Props/Prop/TrafficLight") return true;
            return Named(prop, "traffic light");
        }

        public static bool IsStop(NetLaneProps.Prop prop)
        {
            if (prop == null) return false;
            if (prop.m_finalProp != null && Named(prop.m_finalProp, "stop")) return true;
            return prop.m_prop != null && Named(prop.m_prop, "stop");
        }

        public static bool IsCrossing(PropInfo prop)
        {
            return Named(prop, "crossing") || Named(prop, "barrier") || Named(prop, "level crossing");
        }

        public static bool IsDecor(NetLaneProps.Prop prop)
        {
            if (prop == null) return false;
            if (IsTree(prop)) return false;
            PropInfo p = prop.m_finalProp;
            if (p == null) return false;
            if (IsLight(p) || IsCatenary(p) || IsArrow(p) || IsSign(p) || IsTrafficLight(p) || IsStop(prop) || IsCrossing(p)) return false;
            return true;
        }

        public static bool LaneSide(NetInfo.Lane lane, int side)
        {
            if (lane == null) return false;
            if (side == 1) return Mathf.Abs(lane.m_position) < 0.5f;
            if (side == 0) return lane.m_position < -0.5f;
            return lane.m_position > 0.5f;
        }

        public static BuildingInfo BridgePillar(NetInfo info)
        {
            if (info == null || info.m_netAI == null) return null;
            RoadBridgeAI road = info.m_netAI as RoadBridgeAI;
            if (road != null) return road.m_bridgePillarInfo;
            TrainTrackBridgeAI train = info.m_netAI as TrainTrackBridgeAI;
            if (train != null) return train.m_bridgePillarInfo;
            PedestrianBridgeAI walk = info.m_netAI as PedestrianBridgeAI;
            if (walk != null) return walk.m_bridgePillarInfo;
            MonorailTrackAI mono = info.m_netAI as MonorailTrackAI;
            if (mono != null) return mono.m_bridgePillarInfo;
            MetroTrackBridgeAI metro = info.m_netAI as MetroTrackBridgeAI;
            if (metro != null) return metro.m_bridgePillarInfo;
            return null;
        }

        public static BuildingInfo MiddlePillar(NetInfo info)
        {
            if (info == null || info.m_netAI == null) return null;
            RoadBridgeAI road = info.m_netAI as RoadBridgeAI;
            if (road != null) return road.m_middlePillarInfo;
            TrainTrackBridgeAI train = info.m_netAI as TrainTrackBridgeAI;
            if (train != null) return train.m_middlePillarInfo;
            MonorailTrackAI mono = info.m_netAI as MonorailTrackAI;
            if (mono != null) return mono.m_middlePillarInfo;
            MetroTrackBridgeAI metro = info.m_netAI as MetroTrackBridgeAI;
            if (metro != null) return metro.m_middlePillarInfo;
            return null;
        }

        public static bool HasPillars(NetInfo info)
        {
            return BridgePillar(info) != null || MiddlePillar(info) != null;
        }

        public static float DefaultLightDistance(NetInfo info)
        {
            NetLaneProps.Prop prop = FirstLight(info);
            return prop != null ? prop.m_repeatDistance : 40f;
        }

        public static PropInfo DefaultLight(NetInfo info)
        {
            NetLaneProps.Prop prop = FirstLight(info);
            return prop != null ? prop.m_finalProp : null;
        }

        public static float DefaultTreeDistance(NetInfo info, int side)
        {
            NetLaneProps.Prop prop = FirstTree(info, side);
            return prop != null ? prop.m_repeatDistance : 20f;
        }

        public static TreeInfo DefaultTree(NetInfo info, int side)
        {
            NetLaneProps.Prop prop = FirstTree(info, side);
            return prop != null ? prop.m_tree : null;
        }

        private static NetLaneProps.Prop FirstLight(NetInfo info)
        {
            if (info == null || info.m_lanes == null) return null;
            for (int i = 0; i < info.m_lanes.Length; i++)
            {
                NetLaneProps.Prop[] props = info.m_lanes[i] != null && info.m_lanes[i].m_laneProps != null ? info.m_lanes[i].m_laneProps.m_props : null;
                if (props == null) continue;
                for (int p = 0; p < props.Length; p++)
                    if (props[p] != null && IsLight(props[p].m_finalProp)) return props[p];
            }
            return null;
        }

        private static NetLaneProps.Prop FirstTree(NetInfo info, int side)
        {
            if (info == null || info.m_lanes == null) return null;
            for (int i = 0; i < info.m_lanes.Length; i++)
            {
                if (!LaneSide(info.m_lanes[i], side)) continue;
                NetLaneProps.Prop[] props = info.m_lanes[i].m_laneProps != null ? info.m_lanes[i].m_laneProps.m_props : null;
                if (props == null) continue;
                for (int p = 0; p < props.Length; p++)
                    if (IsTree(props[p])) return props[p];
            }
            return null;
        }

        /// <summary>The ground road, and its slope, elevated piece, bridge and tunnel.</summary>
        public static NetInfo[] Family(NetInfo info)
        {
            if (info == null) return new NetInfo[0];
            NetInfo ground = GroundOf(info);
            List<NetInfo> all = new List<NetInfo>();
            AddKind(all, ground);
            AddKind(all, AssetEditorRoadUtils.TryGetSlope(ground));
            AddKind(all, AssetEditorRoadUtils.TryGetElevated(ground));
            AddKind(all, AssetEditorRoadUtils.TryGetBridge(ground));
            AddKind(all, AssetEditorRoadUtils.TryGetTunnel(ground));
            AddKind(all, info);
            return all.ToArray();
        }

        public static bool SameFamily(NetInfo a, NetInfo b)
        {
            if (a == null || b == null) return false;
            return GroundOf(a) == GroundOf(b);
        }

        /// <summary>The piece the road tool would build between these two ends.</summary>
        public static NetInfo PieceOf(NetInfo tool, NetTool.ControlPoint start, NetTool.ControlPoint end)
        {
            if (tool == null || tool.m_netAI == null) return tool;
            float minElevation = Mathf.Min(start.m_elevation, end.m_elevation);
            float maxElevation = Mathf.Max(start.m_elevation, end.m_elevation);
            float length = Vector3.Distance(start.m_position, end.m_position);
            ToolBase.ToolErrors errors = ToolBase.ToolErrors.None;
            NetInfo made = tool.m_netAI.GetInfo(minElevation, maxElevation, length, start.m_outside, end.m_outside, false, false, ref errors);
            return made != null ? made : tool;
        }

        public static void ForgetFamily()
        {
            _groundOf = null;
        }

        private static Dictionary<NetInfo, NetInfo> _groundOf;

        private static NetInfo GroundOf(NetInfo info)
        {
            if (info == null || info.m_netAI == null) return info;
            if (IsGround(info)) return info;
            RememberGround();
            NetInfo ground;
            if (_groundOf != null && _groundOf.TryGetValue(info, out ground) && ground != null) return ground;
            return info;
        }

        private static bool IsGround(NetInfo info)
        {
            NetAI ai = info.m_netAI;
            return ai is RoadAI || ai is TrainTrackAI || ai is MetroTrackAI || ai is PedestrianPathAI || ai is PedestrianWayAI;
        }

        private static void RememberGround()
        {
            int n = (int)PrefabCollection<NetInfo>.LoadedCount();
            if (n == 0) return;
            if (_groundOf != null) return;
            _groundOf = new Dictionary<NetInfo, NetInfo>();
            for (int i = 0; i < n; i++)
            {
                NetInfo ground = PrefabCollection<NetInfo>.GetLoaded((uint)i);
                if (ground == null || !IsGround(ground)) continue;
                Remember(ground, AssetEditorRoadUtils.TryGetSlope(ground));
                Remember(ground, AssetEditorRoadUtils.TryGetElevated(ground));
                Remember(ground, AssetEditorRoadUtils.TryGetBridge(ground));
                Remember(ground, AssetEditorRoadUtils.TryGetTunnel(ground));
            }
        }

        private static void Remember(NetInfo ground, NetInfo piece)
        {
            if (piece == null || piece == ground || _groundOf.ContainsKey(piece)) return;
            _groundOf[piece] = ground;
        }

        private static void AddKind(List<NetInfo> all, NetInfo info)
        {
            if (info == null || all.Contains(info)) return;
            all.Add(info);
        }

        private static bool Named(PropInfo prop, string word)
        {
            return prop != null && prop.name.ToLower().Contains(word);
        }
    }
}
