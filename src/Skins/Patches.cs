using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using ColossalFramework;
using ColossalFramework.Math;
using HarmonyLib;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>The only file that knows Harmony. A draw reads the skin on this thread and leaves the road type alone.</summary>
    public static class Patches
    {
        public const string Id = "CS1_Skins";
        /// <summary>The game paints each stretch from a map of colors that it fills with GetColor. These are the ones that read the color of the road type there.</summary>
        public static readonly Type[] Colored = { typeof(NetAI), typeof(RoadBaseAI), typeof(TrainTrackBaseAI), typeof(MetroTrackBaseAI), typeof(PedestrianBridgeAI), typeof(PedestrianTunnelAI), typeof(PedestrianWayAI), typeof(RunwayAI), typeof(TaxiwayAI) };
        private static object _harmony;

        public static void Install()
        {
            if (_harmony != null) return;
            Harmony h = new Harmony(Id);
            _harmony = h;
            Bind(h, typeof(NetSegment), "RenderInstance", new Type[] { typeof(RenderManager.CameraInfo), typeof(ushort), typeof(int), typeof(NetInfo), typeof(RenderManager.Instance).MakeByRefType() }, "BeforeSegmentDraw", "AfterDrawFinal", true);
            Bind(h, typeof(NetSegment), "RenderInstance", new Type[] { typeof(RenderManager.CameraInfo), typeof(ushort), typeof(int) }, "BeforeSegmentId", "AfterDrawFinal", true);
            Bind(h, typeof(NetSegment), "RenderSegments", null, null, null, true);
            Bind(h, typeof(NetSegment), "RefreshRoadFence", null, null, null, true);
            Bind(h, typeof(NetSegment), "PopulateGroupData", new Type[] { typeof(ushort), typeof(int), typeof(int), typeof(int), typeof(int).MakeByRefType(), typeof(int).MakeByRefType(), typeof(Vector3), typeof(RenderGroup.MeshData), typeof(Vector3).MakeByRefType(), typeof(Vector3).MakeByRefType(), typeof(float).MakeByRefType(), typeof(float).MakeByRefType(), typeof(bool).MakeByRefType() }, "BeforeSegmentId", "AfterDrawFinal", true);
            Bind(h, typeof(NetSegment), "CalculateGroupData", new Type[] { typeof(ushort), typeof(int), typeof(int).MakeByRefType(), typeof(int).MakeByRefType(), typeof(int).MakeByRefType(), typeof(RenderGroup.VertexArrays).MakeByRefType() }, "BeforeSegmentId", "AfterDrawFinal", true);
            Bind(h, typeof(NetSegment), "TerrainUpdated", null, "BeforeSegmentTerrain", "AfterDrawFinal", true);
            Bind(h, typeof(NetNode), "RenderInstance", new Type[] { typeof(RenderManager.CameraInfo), typeof(ushort), typeof(NetInfo), typeof(int), typeof(NetNode.FlagsLong), typeof(uint).MakeByRefType(), typeof(RenderManager.Instance).MakeByRefType() }, "BeforeNodeDraw", "AfterDrawFinal", true);
            Bind(h, typeof(NetNode), "RenderInstance", new Type[] { typeof(RenderManager.CameraInfo), typeof(ushort), typeof(int) }, "BeforeNodeId", "AfterDrawFinal", true);
            Bind(h, typeof(NetNode), "RenderSegments", null, null, null, true);
            Bind(h, typeof(NetNode), "PopulateGroupData", new Type[] { typeof(ushort), typeof(int), typeof(int), typeof(int), typeof(int).MakeByRefType(), typeof(int).MakeByRefType(), typeof(Vector3), typeof(RenderGroup.MeshData), typeof(Vector3).MakeByRefType(), typeof(Vector3).MakeByRefType(), typeof(float).MakeByRefType(), typeof(float).MakeByRefType(), typeof(bool).MakeByRefType() }, "BeforeNodeId", "AfterDrawFinal", true);
            Bind(h, typeof(NetNode), "CalculateGroupData", new Type[] { typeof(ushort), typeof(int), typeof(int).MakeByRefType(), typeof(int).MakeByRefType(), typeof(int).MakeByRefType(), typeof(RenderGroup.VertexArrays).MakeByRefType() }, "BeforeNodeId", "AfterDrawFinal", true);
            Bind(h, typeof(NetNode), "RefreshJunctionData", null, null, null, true);
            Bind(h, typeof(NetNode), "RefreshEndData", null, null, null, true);
            Bind(h, typeof(NetNode), "RefreshBendData", null, null, null, true);
            Bind(h, typeof(NetNode), "RefreshEndFenceData", null, null, null, true);
            Bind(h, typeof(NetNode), "RefreshBendFenceData", null, null, null, true);
            Bind(h, typeof(NetNode), "TerrainUpdated", null, "BeforeNodeTerrain", "AfterDrawFinal", true);
            Bind(h, typeof(NetNode), "CalculateNode", null, "BeforeCalculateNode", null, false);
            Bind(h, typeof(NetManager), "UpdateSegmentRenderer", null, null, null, true);
            Bind(h, typeof(NetInfo), "RefreshLevelOfDetail", null, null, null, true);
            Bind(h, typeof(RoadBridgeAI), "GetNodeBuilding", null, "BeforePillars", "AfterPillarsFinal", true);
            Bind(h, typeof(TrainTrackBridgeAI), "GetNodeBuilding", null, "BeforePillars", "AfterPillarsFinal", true);
            Bind(h, typeof(PedestrianBridgeAI), "GetNodeBuilding", null, "BeforePillars", "AfterPillarsFinal", true);
            Bind(h, typeof(MonorailTrackAI), "GetNodeBuilding", null, "BeforePillars", "AfterPillarsFinal", true);
            Bind(h, typeof(MetroTrackBridgeAI), "GetNodeBuilding", null, "BeforePillars", "AfterPillarsFinal", true);
            foreach (Type ai in Colored)
            {
                Bind(h, ai, "GetColor", new Type[] { typeof(ushort), typeof(NetSegment).MakeByRefType(), typeof(InfoManager.InfoMode), typeof(InfoManager.SubInfoMode) }, "BeforeSegmentId", "AfterDrawFinal", true);
                Bind(h, ai, "GetColor", new Type[] { typeof(ushort), typeof(NetNode).MakeByRefType(), typeof(InfoManager.InfoMode), typeof(InfoManager.SubInfoMode) }, "BeforeNodeId", "AfterDrawFinal", true);
            }
            BindCreate(h);
            Bind(h, typeof(NetManager), "ReleaseSegment", new Type[] { typeof(ushort), typeof(bool) }, "BeforeReleaseSegment", null, false);
            Bind(h, typeof(NetManager), "ReleaseNode", null, "BeforeReleaseNode", null, false);
            Bind(h, typeof(NetTool), "SplitSegment", null, "BeforeSplit", "AfterSplit", false);
            BindUpgrade(h);
        }

        public static void Remove()
        {
            if (_harmony == null) return;
            ((Harmony)_harmony).UnpatchAll(Id);
            _harmony = null;
            Manager.RefreshColors();
        }

        public static void BeforeSegmentDraw(ushort segmentID, NetInfo info, out Draw.Swap __state)
        {
            __state = Draw.Begin(info, Manager.Segment(segmentID));
        }

        public static void BeforeSegmentId(ushort segmentID, out Draw.Swap __state)
        {
            Look look = Manager.Segment(segmentID);
            if (look == null) { __state = new Draw.Swap(); return; }
            __state = Draw.Begin(SingletonInfo(segmentID, true), look);
        }

        public static void BeforeSegmentTerrain(ushort segmentID, ref NetSegment __instance, out Draw.Swap __state)
        {
            __state = Draw.Begin(__instance.Info, Manager.Segment(segmentID));
        }

        public static void BeforeNodeDraw(ushort nodeID, NetInfo info, NetNode.FlagsLong flags, ref RenderManager.Instance data, out Draw.Swap __state)
        {
            __state = Draw.Begin(info, Manager.Node(nodeID));
            Draw.HideMarks = Draw.WantsBare(nodeID, flags, data.m_dataInt0);
        }

        public static void BeforeNodeId(ushort nodeID, out Draw.Swap __state)
        {
            Look look = Manager.Node(nodeID);
            if (look == null) { __state = new Draw.Swap(); return; }
            __state = Draw.Begin(SingletonInfo(nodeID, false), look);
        }

        public static void BeforeNodeTerrain(ushort nodeID, ref NetNode __instance, out Draw.Swap __state)
        {
            __state = Draw.Begin(__instance.Info, Manager.Node(nodeID));
        }

        public static void AfterDrawFinal(Draw.Swap __state) { Draw.End(__state); }

        public static void BeforeCalculateNode(ushort nodeID)
        {
            if (Manager.Applied.Count == 0 && (Manager.NodeLooks == null || nodeID >= Manager.NodeLooks.Length || Manager.NodeLooks[nodeID] == null)) return;
            Manager.SettleNode(nodeID);
        }

        public static void BeforePillars(ushort nodeID, out Draw.Pillars __state)
        {
            __state = Draw.BeginPillars(Manager.Node(nodeID));
        }

        public static void AfterPillarsFinal(Draw.Pillars __state) { Draw.EndPillars(__state); }

        public static void AfterCreateSegment(ref ushort segment, bool __result)
        {
            if (__result) Manager.OnSegmentCreated(segment);
        }

        public static void BeforeReleaseSegment(ushort segment) { Manager.ReleaseSegment(segment); }
        public static void BeforeReleaseNode(ushort node) { Manager.ReleaseNode(node); }

        public static void BeforeSplit(ushort segment)
        {
            Controller.CopySkin = Manager.Segment(segment);
        }

        /// <summary>The game refuses to upgrade a road to the kind it already is. A different look can still go on.</summary>
        public static void AfterCreateNode(NetInfo info, NetTool.ControlPoint startPoint, NetTool.ControlPoint middlePoint, NetTool.ControlPoint endPoint, ref ToolBase.ToolErrors __result)
        {
            if ((__result & ToolBase.ToolErrors.CannotUpgrade) == 0) return;
            ushort segment = UpgradeSegment(startPoint, middlePoint, endPoint);
            if (segment == 0 || !KeepsPiece(info, segment, startPoint, endPoint)) return;
            if (!Manager.LookDiffers(segment)) return;
            __result &= ~ToolBase.ToolErrors.CannotUpgrade;
        }

        /// <summary>Puts the chosen look on the segment and leaves the road itself, so TM:PE keeps its rules.</summary>
        public static bool BeforeUpgradeLook(NetTool __instance, NetInfo info, NetTool.ControlPoint startPoint, NetTool.ControlPoint middlePoint, NetTool.ControlPoint endPoint, ref bool __result)
        {
            ushort segment = UpgradeSegment(startPoint, middlePoint, endPoint);
            if (segment == 0 || !KeepsPiece(info, segment, startPoint, endPoint)) return true;
            if (!Manager.LookDiffers(segment)) return true;
            NetInfo there = Singleton<NetManager>.instance.m_segments.m_buffer[segment].Info;
            Manager.ApplyToSegment(segment, Manager.ActiveOf(there));
            MarkUpgraded(__instance, segment);
            __result = true;
            return false;
        }

        private static ushort UpgradeSegment(NetTool.ControlPoint startPoint, NetTool.ControlPoint middlePoint, NetTool.ControlPoint endPoint)
        {
            ushort segment = middlePoint.m_segment;
            if (segment == 0 || startPoint.m_segment == segment || endPoint.m_segment == segment) return 0;
            return segment;
        }

        private static bool KeepsPiece(NetInfo tool, ushort segment, NetTool.ControlPoint startPoint, NetTool.ControlPoint endPoint)
        {
            if (!Controller.Running || tool == null || !NetManager.exists) return false;
            NetSegment data = Singleton<NetManager>.instance.m_segments.m_buffer[segment];
            if ((data.m_flags & NetSegment.Flags.Created) == NetSegment.Flags.None) return false;
            if ((data.m_flags & NetSegment.Flags.Collapsed) != NetSegment.Flags.None) return false;
            NetInfo there = data.Info;
            if (there == null || !Kinds.SameFamily(there, tool)) return false;
            return Kinds.PieceOf(tool, startPoint, endPoint) == there;
        }

        private static void MarkUpgraded(NetTool tool, ushort segment)
        {
            if (tool == null) return;
            if (_upgradedField == null) _upgradedField = typeof(NetTool).GetField("m_upgradedSegments", BindingFlags.Instance | BindingFlags.NonPublic);
            if (_upgradedField == null) return;
            System.Collections.Generic.HashSet<ushort> done = _upgradedField.GetValue(tool) as System.Collections.Generic.HashSet<ushort>;
            if (done != null) done.Add(segment);
        }

        private static FieldInfo _upgradedField;

        public static void AfterSplit() { Controller.CopySkin = null; }

        /// <summary>A read of the shared road type becomes a read of the skin on this thread, when a draw has one.</summary>
        public static IEnumerable<CodeInstruction> UseLook(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> all = new List<CodeInstruction>(instructions);
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].opcode != OpCodes.Ldfld) continue;
                FieldInfo field = all[i].operand as FieldInfo;
                MethodInfo after = After(field);
                if (after != null)
                {
                    // The read itself stays, since other mods look for it. The node is kept beside it and both are handed on.
                    CodeInstruction twice = new CodeInstruction(OpCodes.Dup, null);
                    twice.labels.AddRange(all[i].labels);
                    twice.blocks.AddRange(all[i].blocks);
                    all[i].labels.Clear();
                    all[i].blocks.Clear();
                    all.Insert(i, twice);
                    all.Insert(i + 2, new CodeInstruction(OpCodes.Call, after));
                    i += 2;
                    continue;
                }
                MethodInfo helper = Helper(field);
                if (helper == null) continue;
                all[i].opcode = OpCodes.Call;
                all[i].operand = helper;
            }
            return all;
        }

        private static MethodInfo After(FieldInfo field)
        {
            if (field == null || field.DeclaringType != typeof(NetInfo.Node)) return null;
            if (field.Name == "m_nodeMaterial") return typeof(Draw).GetMethod("NodeMaterialOf");
            if (field.Name == "m_lodRenderDistance") return typeof(Draw).GetMethod("NodeDistanceOf");
            return null;
        }

        private static MethodInfo Helper(FieldInfo field)
        {
            if (field == null || field.DeclaringType == null) return null;
            string type = field.DeclaringType.Name;
            string name = field.Name;
            if (type == "NetInfo")
            {
                if (name == "m_lanes") return typeof(Draw).GetMethod("LanesOf");
                if (name == "m_segments") return typeof(Draw).GetMethod("SegmentsOf");
                if (name == "m_color") return typeof(Draw).GetMethod("ColorOf");
                if (name == "m_createPavement") return typeof(Draw).GetMethod("PavementOf");
                if (name == "m_createGravel") return typeof(Draw).GetMethod("GravelOf");
                if (name == "m_createRuining") return typeof(Draw).GetMethod("RuinedOf");
                if (name == "m_clipTerrain") return typeof(Draw).GetMethod("ClipOf");
            }
            if (name == "m_bridgePillarInfo") return typeof(Draw).GetMethod("BridgeOf", new Type[] { field.DeclaringType });
            if (name == "m_middlePillarInfo") return typeof(Draw).GetMethod("MiddleOf", new Type[] { field.DeclaringType });
            if (name == "m_bridgePillarInfo2") return typeof(Draw).GetMethod("Bridge2Of");
            if (name == "m_bridgePillarInfo3") return typeof(Draw).GetMethod("Bridge3Of");
            if (name == "m_bridgePillarInfos") return typeof(Draw).GetMethod("ManyOf");
            return null;
        }

        private static void Bind(Harmony h, Type type, string name, Type[] args, string before, string after, bool look)
        {
            if (args == null)
            {
                MethodInfo[] all = type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                int found = 0;
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].Name != name) continue;
                    h.Patch(all[i], Mine(before), null, look ? Mine("UseLook") : null, Mine(after));
                    found++;
                }
                if (found == 0) Mod.Log("Could not find " + type.Name + "." + name);
                return;
            }
            MethodInfo method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, args, null);
            if (method == null) { Mod.Log("Could not find " + type.Name + "." + name); return; }
            h.Patch(method, Mine(before), null, look ? Mine("UseLook") : null, Mine(after));
        }

        private static void BindCreate(Harmony h)
        {
            MethodInfo[] all = typeof(NetManager).GetMethods(BindingFlags.Instance | BindingFlags.Public);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].Name != "CreateSegment") continue;
                h.Patch(all[i], null, Mine("AfterCreateSegment"), null, null);
            }
        }

        private static void BindUpgrade(Harmony h)
        {
            MethodInfo[] nodes = typeof(NetTool).GetMethods(BindingFlags.Static | BindingFlags.Public);
            int found = 0;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i].Name != "CreateNode" || nodes[i].GetParameters().Length != 19) continue;
                h.Patch(nodes[i], null, Mine("AfterCreateNode"), null, null);
                found++;
            }
            if (found == 0) Mod.Log("Could not find NetTool.CreateNode");
            MethodInfo[] steps = typeof(NetTool).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic);
            found = 0;
            for (int i = 0; i < steps.Length; i++)
            {
                if (steps[i].Name != "CreateNodeImpl" || steps[i].GetParameters().Length != 6) continue;
                h.Patch(steps[i], Mine("BeforeUpgradeLook"), null, null, null);
                found++;
            }
            if (found == 0) Mod.Log("Could not find NetTool.CreateNodeImpl");
        }

        private static HarmonyMethod Mine(string name)
        {
            if (name == null) return null;
            return new HarmonyMethod(typeof(Patches).GetMethod(name, BindingFlags.Static | BindingFlags.Public));
        }

        private static NetInfo SingletonInfo(ushort id, bool segment)
        {
            if (!NetManager.exists) return null;
            if (segment) return NetManager.instance.m_segments.m_buffer[id].Info;
            return NetManager.instance.m_nodes.m_buffer[id].Info;
        }
    }
}
