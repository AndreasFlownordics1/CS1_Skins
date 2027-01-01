using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ColossalFramework;
using CS1Skins;
using ICities;
using UnityEngine;

internal static class GameTests
{
    private static int _failed, _passed;

    private static void Check(bool ok, string name)
    {
        if (ok) _passed++;
        else { _failed++; Console.WriteLine("FAILED: " + name); }
    }

    private static int Main()
    {
        string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CS1_Skins");
        string dll = Path.Combine(folder, "CS1_Skins.dll");
        string names = Path.Combine(folder, "NetworkSkins.dll");
        Check(File.Exists(dll), "the finished mod is there");
        Check(File.Exists(names), "the small file with the old names is there");
        if (File.Exists(dll))
        {
            Assembly mod = Assembly.LoadFrom(dll);
            Check(mod.GetName().Name == "CS1_Skins", "the file is named CS1_Skins");
            Type user = mod.GetType("CS1Skins.Mod");
            Check(user != null && typeof(IUserMod).IsAssignableFrom(user), "the game can turn it on");
            Check(mod.GetType("CS1Skins.Patches") != null, "the patches are in the file");
            Check(mod.GetType("CS1Skins.Controller+Host") != null, "the open button is kept on the screen");
            Check(mod.GetType("CS1Skins.CityData").GetMethod("LoadPending") != null, "skins can be read after the city has started");
            Check(mod.GetType("CS1Skins.Lists").GetMethod("Forget") != null, "the lists of pillars and lights can be forgotten");
            Check(mod.GetType("CS1Skins.Text").GetField("OpenTip") != null, "the open button has a name the player can read");
            Check(mod.GetType("CS1Skins.Text").GetField("Distance") != null, "the panel has a name for the distance");
            Check(mod.GetType("CS1Skins.Controller").GetMethod("SetDistance") != null, "the distance of lights and trees can be set");
            Check(mod.GetType("CS1Skins.Kinds").GetMethod("Family") != null, "a road keeps its elevated pieces, bridges and tunnels together");
            Check(mod.GetType("CS1Skins.Patches").GetMethod("BeforeUpgradeLook") != null, "a road of the same kind can take a new look");
            Check(mod.GetType("CS1Skins.Manager").GetMethod("LookDiffers") != null, "a new look can be told from the look a segment already has");
            Check(mod.GetType("CS1Skins.Controller").GetMethod("CopyFrom") != null, "the pipette can copy a look");
            Check(mod.GetType("CS1Skins.Draw").GetMethod("NodeMeshOf") != null, "intersection markings can be left undrawn");
            Check(mod.GetType("CS1Skins.Manager").GetMethod("SaveActive") != null, "the last choice can be saved");
            Check(typeof(NetTool).GetMethod("CreateNode", BindingFlags.Static | BindingFlags.Public, null, new Type[] { typeof(NetInfo), typeof(NetTool.ControlPoint), typeof(NetTool.ControlPoint), typeof(NetTool.ControlPoint), typeof(FastList<NetTool.NodePosition>), typeof(int), typeof(bool), typeof(bool), typeof(bool), typeof(bool), typeof(bool), typeof(bool), typeof(bool), typeof(ushort), typeof(ushort).MakeByRefType(), typeof(ushort).MakeByRefType(), typeof(ushort).MakeByRefType(), typeof(int).MakeByRefType(), typeof(int).MakeByRefType() }, null) != null, "the game still asks CreateNode before an upgrade");
            Check(mod.GetType("CS1Skins.Record") != null, "the city record can be read");
            Check(Record.CurrentKey == "NetworkSkins_APPLIED_SKINS", "the city key stays the old one");
            Check(Record.LegacyKey == "NetworkSkins_SEGMENTS", "the old city key is still read");
            Roundtrip();
            Check(typeof(NetManager).GetField("m_segments") != null, "the game still has the segment list");
            Check(NetManager.MAX_SEGMENT_COUNT == 36864, "the game's own segment limit is still 36864");
            Check(NetManager.MAX_NODE_COUNT == 32768, "the game's own node limit is still 32768");
        PictureChecks();
        ColorChecks();
            DrawChecks();
        }
        if (File.Exists(names))
        {
            Assembly old = Assembly.LoadFrom(names);
            Check(old.GetName().Name == "NetworkSkins", "the small file is named NetworkSkins");
            Check(old.GetType("NetworkSkins.Skins.NetworkSkinManager") != null, "Roads and Select can find the manager");
            Check(old.GetType("NetworkSkins.Skins.NetworkSkin") != null, "Roads can find a skin");
            Check(old.GetType("NetworkSkins.Skins.NetworkSkin").GetField("_modifiers", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public) != null, "Roads can read the parts of a skin");
            Check(old.GetType("NetworkSkins.API.NSAPI") != null, "Adaptive Networks can find NSAPI");
            Check(old.GetType("NetworkSkins.Patches._NetNode.NetNodeCalculateNodePatch") != null, "Roads can settle a node");
            Check(old.GetType("NetworkSkins.Skins.Serialization.ModifierDataSerializer") != null, "Select can write a look");
            Type manager = old.GetType("NetworkSkins.Skins.NetworkSkinManager");
            Check(manager.GetField("SegmentSkins") != null && manager.GetField("AppliedSkins") != null, "Roads can read the skins of the city");
            Check(manager.GetMethod("PasteSegmentSkin") != null && manager.GetMethod("UsageRemoved") != null, "Roads can put a skin on a changed road");
            Check(manager.GetMethod("UpdateNodeSkin") != null, "Select can put a skin on a node");
            Check(manager.GetProperty("instance") != null, "Roads and Select can find the manager");
            Check(old.GetType("ICities.IUserMod") == null, "the small file is not a second mod");
            Type user = old.GetType("NetworkSkins.NetworkSkinsMod");
            Check(user == null, "the small file does not look like the old mod");
        }
        Console.WriteLine(_passed + " game checks passed, " + _failed + " failed.");
        return _failed == 0 ? 0 : 1;
    }

    private static void Roundtrip()
    {
        CityRecord city = new CityRecord();
        SkinRecord skin = new SkinRecord();
        skin.Prefab = "Basic Road";
        skin.Parts.Add(Part.PillarOf(0, null));
        skin.Parts.Add(Part.LightOf("Street Light", 32f));
        skin.Parts.Add(Part.TreeOf(0, null, 20f));
        skin.Parts.Add(Part.CatenaryOf(null));
        skin.Parts.Add(Part.ColorOf(10, 20, 30, 255));
        skin.Parts.Add(Part.SurfaceOf(1));
        skin.Parts.Add(Part.DecorOf(new bool[] { true, false, true, false, false, false, true }));
        skin.Parts.Add(Part.CustomOf("adaptive"));
        city.Skins.Add(skin);
        city.Segments = new ushort[Record.SegmentCount];
        city.Nodes = new ushort[Record.NodeCount];
        city.Segments[12] = 1;
        city.Nodes[4] = 1;
        byte[] data = Record.Write(city);
        CityRecord back = Record.Read(data);
        Check(!back.Failed, "a written record can be read");
        Check(back.Skins.Count == 1 && back.Skins[0].Prefab == "Basic Road", "the network name comes back");
        Check(back.Skins[0].Parts.Count == 8, "every kind of change comes back");
        Check(back.Skins[0].Parts[0].Name == null && back.Skins[0].Parts[0].Kind == PartKind.Pillar, "a removed pillar stays removed");
        Check(back.Skins[0].Parts[1].Name == "Street Light" && back.Skins[0].Parts[1].Distance == 32f, "a light and its distance come back");
        Check(back.Segments[12] == 1 && back.Nodes[4] == 1, "the segment and the node still point at the skin");
        byte[] parts = Record.WriteParts(skin.Parts);
        List<Part> again = Record.ReadParts(parts);
        Check(Part.SameList(skin.Parts, again), "Select can write and read the parts of a look");
    }

    /// <summary>The draw must not leave a road type without lanes, even when RenderSegments ends in the middle.</summary>
    private static void PictureChecks()
    {
        Color32 back = Pictures.Backdrop;
        Color32[] raw = new Color32[36];
        for (int i = 0; i < raw.Length; i++) raw[i] = back;
        Check(Pictures.Develop(raw, 2, 3) == null, "an empty picture is not shown");
        for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) raw[y * 6 + x] = new Color32(40, 40, 40, 0);
        Color32[] small = Pictures.Develop(raw, 2, 3);
        Check(small.Length == 4 && small[0].r > 110 && small[0].a == 255, "a dark pillar is made bright and can be seen");
        Check(small[3].r == back.r && small[3].g == back.g && small[3].b == back.b, "the backdrop keeps its color");
        for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) raw[y * 6 + x] = new Color32(200, 200, 200, 255);
        Check(Pictures.Develop(raw, 2, 3)[0].r == 200, "a bright pillar is left as it is");
    }

    /// <summary>A kind of road whose color is read in a place the mod does not know would keep its old color.</summary>
    private static void ColorChecks()
    {
        int reads = 0;
        foreach (Type t in typeof(NetAI).Assembly.GetTypes())
        {
            if (!typeof(NetAI).IsAssignableFrom(t)) continue;
            foreach (MethodInfo m in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                if (m.Name != "GetColor" || m.GetMethodBody() == null) continue;
                byte[] il = m.GetMethodBody().GetILAsByteArray();
                bool found = false;
                for (int i = 0; i + 4 < il.Length && !found; i++)
                {
                    if (il[i] != 0x7B || il[i + 4] != 0x04) continue;
                    try { FieldInfo f = m.Module.ResolveField(BitConverter.ToInt32(il, i + 1)); found = f.DeclaringType == typeof(NetInfo) && f.Name == "m_color"; }
                    catch (ArgumentException) { }
                }
                if (!found) continue;
                reads++;
                Check(Array.IndexOf(Patches.Colored, t) >= 0, "the color of a skin is used in " + t.Name + ".GetColor");
            }
        }
        Check(reads == 2 * Patches.Colored.Length, "every kind of road in the list reads its color for segments and nodes");
    }

    private static void DrawChecks()
    {
        NetInfo info = Road();
        Look look = Skin(info);
        Alive(info);
        NetInfo.Lane[] lanes = info.m_lanes;
        NetInfo.Segment[] segments = info.m_segments;
        Color color = info.m_color;
        Draw.Swap outer = Draw.Begin(info, look);
        Check(info.m_lanes == lanes && info.m_segments == segments, "a draw does not write the road type's lanes");
        Check(Draw.LanesOf(info) == look.Lanes && Draw.SegmentsOf(info) == look.Segments, "the draw reads the skin's lanes and pieces");
        Check(info.m_lanes == lanes && info.m_lanes != null, "after RenderSegments the road type still has its lanes");
        Check(info.m_color.a == color.a && info.m_createPavement, "after RenderSegments the road type still has its colour and pavement");
        Draw.End(outer);
        Check(info.m_lanes == lanes && info.m_segments == segments && info.m_color.a == color.a && info.m_createPavement && info.m_clipTerrain, "after the whole draw the road type is as it was");
        Check(Draw.LanesOf(info) == lanes, "with no draw in progress the road type's own lanes are read");
        NetInfo.Node node = new NetInfo.Node();
        Check(Draw.NodeMeshOf(node) == node.m_nodeMesh, "with no hidden markings the node keeps its own mesh");
        Look marked = Skin(info);
        marked.HideNodeMarks = true;
        Draw.Swap marks = Draw.Begin(info, marked);
        bool hid = Draw.CurrentLook == marked && Draw.CurrentLook.HideNodeMarks;
        bool threw = false;
        try { Draw.NodeMeshOf(node); }
        catch (Exception) { threw = true; }
        Draw.End(marks);
        Check(hid && !threw, "hidden intersection markings are read while the node is drawn");
        Check(Draw.NodeMeshOf(node) == node.m_nodeMesh, "after that draw the node keeps its own mesh");

        bool sawNull = false;
        bool[] stop = new bool[1];
        System.Threading.Thread other = new System.Threading.Thread(delegate()
        {
            while (!stop[0])
            {
                Draw.Swap swap = Draw.Begin(info, look);
                Draw.End(swap);
            }
        });
        other.Start();
        for (int i = 0; i < 20000; i++)
        {
            Draw.Swap swap = Draw.Begin(info, look);
            if (info.m_lanes == null) sawNull = true;
            Draw.End(swap);
            if (info.m_lanes == null) sawNull = true;
        }
        stop[0] = true;
        other.Join();
        Check(!sawNull && info.m_lanes == lanes && info.m_segments == segments && info.m_createPavement, "two threads drawing the same road type never clear its lanes");

        Draw.Swap held = Draw.Begin(info, look);
        try { throw new InvalidOperationException("draw"); }
        catch (InvalidOperationException) { }
        Check(info.m_lanes == lanes && info.m_segments == segments && info.m_createPavement, "an exception in the middle of a draw still leaves the road type as it was");
        Draw.End(held);
        Check(Draw.LanesOf(info) == lanes, "after that exception the road type's own lanes are read again");
    }

    private static NetInfo Road()
    {
        NetInfo info = (NetInfo)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(NetInfo));
        info.m_lanes = new NetInfo.Lane[] { new NetInfo.Lane(), new NetInfo.Lane() };
        info.m_segments = new NetInfo.Segment[] { new NetInfo.Segment() };
        info.m_color = new Color(1f, 1f, 1f, 1f);
        info.m_createPavement = true;
        info.m_createGravel = false;
        info.m_createRuining = false;
        info.m_clipTerrain = true;
        Alive(info);
        return info;
    }

    /// <summary>A road made outside the game is treated as missing until Unity's own pointer is set.</summary>
    private static void Alive(UnityEngine.Object target)
    {
        System.Reflection.FieldInfo cached = typeof(UnityEngine.Object).GetField("m_CachedPtr", BindingFlags.Instance | BindingFlags.NonPublic);
        if (cached != null) cached.SetValue(target, new IntPtr(1));
    }

    private static Look Skin(NetInfo info)
    {
        Look look = new Look();
        look.Prefab = info;
        look.Lanes = new NetInfo.Lane[] { new NetInfo.Lane() };
        look.Segments = new NetInfo.Segment[] { new NetInfo.Segment(), new NetInfo.Segment() };
        look.Color = new Color(0.2f, 0.3f, 0.4f, 1f);
        look.Pavement = false;
        look.Clip = false;
        return look;
    }
}
