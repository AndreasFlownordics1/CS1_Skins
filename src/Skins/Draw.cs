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

        public static Swap Begin(NetInfo info, Look look)
        {
            Swap swap = new Swap();
            swap.Look = CurrentLook;
            swap.Lanes = CurrentLanes;
            swap.Segments = CurrentSegments;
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
        }

        public static Swap Held()
        {
            Swap swap = new Swap();
            swap.Look = CurrentLook;
            swap.Lanes = CurrentLanes;
            swap.Segments = CurrentSegments;
            swap.Held = true;
            CurrentLook = null;
            CurrentLanes = null;
            CurrentSegments = null;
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

        /// <summary>The close-up junction draws this mesh. An empty mesh leaves the road and takes the markings away.</summary>
        public static Mesh NodeMeshOf(NetInfo.Node node)
        {
            if (node == null) return null;
            if (CurrentLook != null && CurrentLook.HideNodeMarks)
            {
                Mesh empty = EmptyMarks();
                if (empty != null) return empty;
            }
            return node.m_nodeMesh;
        }

        private static Mesh _emptyMarks;

        private static Mesh EmptyMarks()
        {
            if (_emptyMarks == null)
            {
                try
                {
                    _emptyMarks = new Mesh();
                    _emptyMarks.name = "CS1_Skins empty marks";
                }
                catch (System.Exception)
                {
                    return null;
                }
            }
            return _emptyMarks;
        }
    }
}
