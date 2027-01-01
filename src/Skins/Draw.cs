using UnityEngine;

namespace CS1Skins
{
    /// <summary>Holds the skin for the draw on this thread. The shared road type is never written.</summary>
    public static class Draw
    {
        public struct Swap
        {
            public Look Look;
            public NetInfo.Lane[] Lanes;
            public NetInfo.Segment[] Segments;
            public bool Marks;
            public bool Held;
        }

        public struct Pillars
        {
            public Look Look;
            public bool Held;
        }

        [System.ThreadStatic] public static Look CurrentLook;
        [System.ThreadStatic] public static NetInfo.Lane[] CurrentLanes;
        [System.ThreadStatic] public static NetInfo.Segment[] CurrentSegments;
        [System.ThreadStatic] public static bool HideMarks;

        public static Swap Begin(NetInfo info, Look look)
        {
            Swap swap = new Swap();
            swap.Look = CurrentLook;
            swap.Lanes = CurrentLanes;
            swap.Segments = CurrentSegments;
            swap.Marks = HideMarks;
            swap.Held = true;
            if (info == null || look == null || look.MissingPrefab) return swap;
            CurrentLook = look;
            CurrentLanes = look.Lanes;
            CurrentSegments = look.Segments;
            return swap;
        }

        public static void End(Swap swap)
        {
            if (!swap.Held) return;
            CurrentLook = swap.Look;
            CurrentLanes = swap.Lanes;
            CurrentSegments = swap.Segments;
            HideMarks = swap.Marks;
        }

        public static Swap Held()
        {
            Swap swap = new Swap();
            swap.Look = CurrentLook;
            swap.Lanes = CurrentLanes;
            swap.Segments = CurrentSegments;
            swap.Marks = HideMarks;
            swap.Held = true;
            CurrentLook = null;
            CurrentLanes = null;
            CurrentSegments = null;
            HideMarks = false;
            return swap;
        }

        public static Pillars BeginPillars(Look look)
        {
            Pillars p = new Pillars();
            p.Look = CurrentLook;
            p.Held = true;
            if (look != null && !look.MissingPrefab) CurrentLook = look;
            return p;
        }

        public static void EndPillars(Pillars p)
        {
            if (!p.Held) return;
            CurrentLook = p.Look;
        }

        public static NetInfo.Lane[] LanesOf(NetInfo info)
        {
            if (CurrentLanes != null) return CurrentLanes;
            return info == null ? null : info.m_lanes;
        }

        public static NetInfo.Segment[] SegmentsOf(NetInfo info)
        {
            if (CurrentSegments != null) return CurrentSegments;
            return info == null ? null : info.m_segments;
        }

        public static Color ColorOf(NetInfo info)
        {
            if (CurrentLook != null) return CurrentLook.Color;
            return info == null ? new Color() : info.m_color;
        }

        public static bool PavementOf(NetInfo info)
        {
            if (CurrentLook != null) return CurrentLook.Pavement;
            return info != null && info.m_createPavement;
        }

        public static bool GravelOf(NetInfo info)
        {
            if (CurrentLook != null) return CurrentLook.Gravel;
            return info != null && info.m_createGravel;
        }

        public static bool RuinedOf(NetInfo info)
        {
            if (CurrentLook != null) return CurrentLook.Ruined;
            return info != null && info.m_createRuining;
        }

        public static bool ClipOf(NetInfo info)
        {
            if (CurrentLook != null) return CurrentLook.Clip;
            return info != null && info.m_clipTerrain;
        }

        public static BuildingInfo BridgeOf(RoadBridgeAI ai)
        {
            if (CurrentLook != null) return CurrentLook.BridgePillar;
            return ai == null ? null : ai.m_bridgePillarInfo;
        }

        public static BuildingInfo MiddleOf(RoadBridgeAI ai)
        {
            if (CurrentLook != null) return CurrentLook.MiddlePillar;
            return ai == null ? null : ai.m_middlePillarInfo;
        }

        public static BuildingInfo BridgeOf(TrainTrackBridgeAI ai)
        {
            if (CurrentLook != null) return CurrentLook.BridgePillar;
            return ai == null ? null : ai.m_bridgePillarInfo;
        }

        public static BuildingInfo MiddleOf(TrainTrackBridgeAI ai)
        {
            if (CurrentLook != null) return CurrentLook.MiddlePillar;
            return ai == null ? null : ai.m_middlePillarInfo;
        }

        public static BuildingInfo BridgeOf(PedestrianBridgeAI ai)
        {
            if (CurrentLook != null) return CurrentLook.BridgePillar;
            return ai == null ? null : ai.m_bridgePillarInfo;
        }

        public static BuildingInfo[] ManyOf(PedestrianBridgeAI ai)
        {
            if (CurrentLook != null) return CurrentLook.BridgePillars;
            return ai == null ? null : ai.m_bridgePillarInfos;
        }

        public static BuildingInfo BridgeOf(MonorailTrackAI ai)
        {
            if (CurrentLook != null) return CurrentLook.BridgePillar;
            return ai == null ? null : ai.m_bridgePillarInfo;
        }

        public static BuildingInfo Bridge2Of(MonorailTrackAI ai)
        {
            if (CurrentLook != null) return CurrentLook.BridgePillar2;
            return ai == null ? null : ai.m_bridgePillarInfo2;
        }

        public static BuildingInfo Bridge3Of(MonorailTrackAI ai)
        {
            if (CurrentLook != null) return CurrentLook.BridgePillar3;
            return ai == null ? null : ai.m_bridgePillarInfo3;
        }

        public static BuildingInfo MiddleOf(MonorailTrackAI ai)
        {
            if (CurrentLook != null) return CurrentLook.MiddlePillar;
            return ai == null ? null : ai.m_middlePillarInfo;
        }

        public static BuildingInfo BridgeOf(MetroTrackBridgeAI ai)
        {
            if (CurrentLook != null) return CurrentLook.BridgePillar;
            return ai == null ? null : ai.m_bridgePillarInfo;
        }

        public static BuildingInfo MiddleOf(MetroTrackBridgeAI ai)
        {
            if (CurrentLook != null) return CurrentLook.MiddlePillar;
            return ai == null ? null : ai.m_middlePillarInfo;
        }

        public static NetInfo.Segment[] Resolve(NetInfo.Segment[] original)
        {
            return CurrentSegments ?? original;
        }

        /// <summary>Crossings and stop lines are painted on the surface of the junction. So the surface stays and is drawn with another material.</summary>
        public static Material NodeMaterialOf(NetInfo.Node node, Material own)
        {
            return Bare(node) ? Marks.Without(own) : own;
        }

        /// <summary>The simple model for a distance has the markings too, so the full one is drawn as far as the game draws single junctions.</summary>
        public static float NodeDistanceOf(NetInfo.Node node, float own)
        {
            return Bare(node) ? Mathf.Max(own, 100000f) : own;
        }

        /// <summary>Tracks and wires through the junction have no crossings. A node from Adaptive Networks is a class of its own, with pictures laid out in another way.</summary>
        private static bool Bare(NetInfo.Node node)
        {
            return HideMarks && node != null && !node.m_directConnect && node.GetType() == typeof(NetInfo.Node);
        }

        /// <summary>Each road into a junction is drawn by itself, and its own segment says whether the markings go.</summary>
        public static bool WantsBare(ushort node, NetNode.FlagsLong flags, int data)
        {
            if ((flags & NetNode.FlagsLong.Junction) == 0 || (data & 0x88) != 0 || Manager.Applied.Count == 0 || !NetManager.exists) return false;
            NetManager net = NetManager.instance;
            ushort segment = net.m_nodes.m_buffer[node].GetSegment(data & 7);
            if (segment == 0) return false;
            Look look = Manager.Segment(segment);
            if (look == null || !look.HideNodeMarks) return false;
            NetInfo info = net.m_segments.m_buffer[segment].Info;
            return info != null && info.m_netAI is RoadBaseAI;
        }
    }
}
