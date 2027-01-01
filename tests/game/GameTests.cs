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
            Pasting();
            Check(mod.GetType("CS1Skins.Draw").GetMethod("NodeMeshOf") == null, "the surface of a junction is never taken away");
            Check(mod.GetType("CS1Skins.Manager").GetMethod("SaveActive") != null, "the last choice can be saved");
            Check(typeof(NetTool).GetMethod("CreateNode", BindingFlags.Static | BindingFlags.Public, null, new Type[] { typeof(NetInfo), typeof(NetTool.ControlPoint), typeof(NetTool.ControlPoint), typeof(NetTool.ControlPoint), typeof(FastList<NetTool.NodePosition>), typeof(int), typeof(bool), typeof(bool), typeof(bool), typeof(bool), typeof(bool), typeof(bool), typeof(bool), typeof(ushort), typeof(ushort).MakeByRefType(), typeof(ushort).MakeByRefType(), typeof(ushort).MakeByRefType(), typeof(int).MakeByRefType(), typeof(int).MakeByRefType() }, null) != null, "the game still asks CreateNode before an upgrade");
            Check(mod.GetType("CS1Skins.Record") != null, "the city record can be read");
            Check(Record.CurrentKey == "NetworkSkins_APPLIED_SKINS", "the city key stays the old one");
            Check(Record.LegacyKey == "NetworkSkins_SEGMENTS", "the old city key is still read");
            Roundtrip();
            OldCity();
            Picking();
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

    private static void Pasting()
    {
        List<Part> copied = new List<Part>(), own = new List<Part>();
        copied.Add(Part.LightOf("Lamp", 30f));
        copied.Add(new Part { Kind = PartKind.Custom, Custom = "theirs" });
        own.Add(Part.PillarOf(0, "Old"));
        own.Add(new Part { Kind = PartKind.Custom, Custom = "mine" });
        Check(Part.SameList(Controller.Pasted(copied, own, true), copied), "the same kind of road gets the whole look");
        List<Part> other = Controller.Pasted(copied, own, false);
        Check(other.Count == 2 && other[0].Name == "Lamp" && other[1].Custom == "mine" && copied[1].Custom == "theirs", "another kind of road keeps what other mods stored in its own look");
        Check(Controller.Pasted(new List<Part>(), null, false).Count == 0, "the game's own look can be pasted too");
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
        Check(!back.Failed, "a written record can be read: " + back.Error);
        Check(back.Skins.Count == 1 && back.Skins[0].Prefab == "Basic Road", "the network name comes back");
        Check(back.Skins[0].Parts.Count == 8, "every kind of change comes back");
        Check(back.Skins[0].Parts[0].Name == null && back.Skins[0].Parts[0].Kind == PartKind.Pillar, "a removed pillar stays removed");
        Check(back.Skins[0].Parts[1].Name == "Street Light" && back.Skins[0].Parts[1].Distance == 32f, "a light and its distance come back");
        Check(back.Segments[12] == 1 && back.Nodes[4] == 1, "the segment and the node still point at the skin");
        byte[] parts = Record.WriteParts(skin.Parts);
        List<Part> again = Record.ReadParts(parts);
        Check(Part.SameList(skin.Parts, again), "Select can write and read the parts of a look");
    }

    /// <summary>A city as Network Skins saves it. Its class name stands in front of the data, so our own writer alone proves nothing.</summary>
    private static void OldCity()
    {
        CityRecord city = Record.Read(Saved(new NetworkSkins.Skins.Serialization.NetworkSkinDataContainer(), 2u));
        Check(!city.Failed, "a city from Network Skins can be read: " + city.Error);
        if (city.Failed) return;
        Check(city.Skins.Count == 1 && city.Skins[0].Prefab == "Basic Road Bridge" && city.Skins[0].Parts.Count == 8, "every look of that city is there");
        List<Part> parts = city.Skins[0].Parts;
        Check(parts[0].Kind == PartKind.Surface && parts[0].Number == 2 && parts[1].R == 9 && parts[1].A == 255, "its ground and color are there");
        Check(parts[2].Name == "Old Light" && parts[2].Distance == 24f && parts[3].Number == 2 && parts[3].Name == "Old Tree", "its lights and trees are there");
        Check(parts[4].Number == 1 && parts[4].Name == null && parts[5].Name == "Old Wire", "its removed pillar and its wires are there");
        Check(parts[6].Flags[0] && !parts[6].Flags[1] && parts[6].Flags[6] && parts[7].Custom == "<data />", "its hidden markings and what other mods stored are there");
        Check(city.Segments.Length == 36864 && city.Segments[36863] == 1 && city.Nodes[32767] == 1, "the last segment and node keep their look");
        Check(Record.Trim(new ushort[65536], Record.SegmentCount).Length == 36864, "a longer list without looks beyond the game's own is written as long as the game's");
        ushort[] more = new ushort[65536]; more[65000] = 7;
        CityRecord big = new CityRecord(); big.Segments = Record.Trim(more, Record.SegmentCount); big.Nodes = new ushort[Record.NodeCount];
        big = Record.Read(Record.Write(big));
        Check(!big.Failed && big.Segments.Length == 65001 && big.Segments[65000] == 7, "a look on a road beyond the game's own list comes back");
        byte[] ours = Record.Write(city);
        Check(NameIn(ours) == "NetworkSkins.Skins.Serialization.NetworkSkinDataContainer, NetworkSkins, Version=1.3.9594.36333, Culture=neutral, PublicKeyToken=null", "a city saved here has the class name Network Skins looks for");
        Check(Same(Record.Read(ours), city), "and it can be read again");
        List<Part> copied = Record.ReadParts(Saved(new NetworkSkins.Skins.Serialization.ModifierDataSerializer.Data(), 2u));
        Check(copied.Count == 1 && copied[0].Name == "Old Wire", "a look that Select or Move It kept from Network Skins can be read");
        Check(NameIn(Record.WriteParts(copied)).StartsWith("NetworkSkins.Skins.Serialization.ModifierDataSerializer+Data, NetworkSkins, "), "a look on its own has the old name too");

        // Cities saved with Skins 0.1.0 and 0.2.0 have our own class name.
        CityRecord first = new CityRecord();
        first.Skins.Add(new SkinRecord { Prefab = "Our Road" });
        first.Segments = new ushort[] { 1 };
        first.Nodes = new ushort[] { 0 };
        Record.Container box = new Record.Container();
        box.City = first;
        CityRecord again = Record.Read(Saved(box, 2u));
        Check(!again.Failed && again.Skins.Count == 1 && again.Skins[0].Prefab == "Our Road", "a city saved with an earlier version of Skins can still be read");

        using (MemoryStream stream = new MemoryStream())
        {
            ColossalFramework.IO.DataSerializer.SerializeArray(stream, ColossalFramework.IO.DataSerializer.Mode.Memory, 0u, new NetworkSkins.Data.SegmentData[] { null, new NetworkSkins.Data.SegmentData(), null });
            CityRecord oldest = Record.ReadLegacy(stream.ToArray());
            Check(!oldest.Failed && oldest.Skins.Count == 1 && oldest.Segments[1] == 1 && oldest.Skins[0].Parts[0].Name == "First Light", "a city from the first Network Skins can be read: " + oldest.Error);
        }
        Check(Record.Read(new byte[] { 0, 0, 0, 2, 254, 254, 0, 0, 0 }).Failed, "data of another kind is not taken for skins");
    }

    private static bool Same(CityRecord a, CityRecord b)
    {
        if (a.Failed || a.Skins.Count != b.Skins.Count || a.Segments.Length != b.Segments.Length || a.Nodes.Length != b.Nodes.Length) return false;
        for (int i = 0; i < a.Skins.Count; i++) if (a.Skins[i].Prefab != b.Skins[i].Prefab || !Part.SameList(a.Skins[i].Parts, b.Skins[i].Parts)) return false;
        for (int i = 0; i < a.Segments.Length; i++) if (a.Segments[i] != b.Segments[i]) return false;
        for (int i = 0; i < a.Nodes.Length; i++) if (a.Nodes[i] != b.Nodes[i]) return false;
        return true;
    }

    private static byte[] Saved(ColossalFramework.IO.IDataContainer box, uint version)
    {
        using (MemoryStream stream = new MemoryStream())
        {
            ColossalFramework.IO.DataSerializer.Serialize(stream, ColossalFramework.IO.DataSerializer.Mode.Memory, version, box);
            return stream.ToArray();
        }
    }

    /// <summary>The name the game itself reads, caught where Network Skins catches it.</summary>
    private static string NameIn(byte[] data)
    {
        string name = null;
        try
        {
            using (MemoryStream stream = new MemoryStream(data))
                ColossalFramework.IO.DataSerializer.Deserialize<ColossalFramework.IO.IDataContainer>(stream, ColossalFramework.IO.DataSerializer.Mode.Memory, delegate(string n) { name = n; return null; });
        }
        catch (Exception) { }
        return name;
    }

    /// <summary>The game leaves segments out of a search as it is made, and then a click on a road finds nothing.</summary>
    private static void Picking()
    {
        ToolBase.RaycastInput aim = SkinTool.Aim(new Ray(Vector3.up, Vector3.down), 1000f, ItemClass.Service.Road, ItemClass.Layer.Default);
        Check(aim.m_ignoreSegmentFlags == NetSegment.Flags.None, "a click on a road looks for segments");
        Check(aim.m_ignoreNodeFlags == NetNode.Flags.All, "a click on a road does not stop at a node");
        Check(aim.m_netService.m_service == ItemClass.Service.Road && aim.m_length == 1000f, "a click looks for the kind it was asked for");
        Check(SkinTool.LayersOf(InfoManager.InfoMode.None) == ItemClass.Layer.Default, "a click on the ground does not take a tunnel");
        Check(SkinTool.LayersOf(InfoManager.InfoMode.Underground) == ItemClass.Layer.MetroTunnels, "a tunnel can be clicked in the underground view");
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
        MarkChecks(info);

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

    /// <summary>The markings are painted on the surface of the junction. Taking the model away left a white hole.</summary>
    private static void MarkChecks(NetInfo info)
    {
        NetInfo.Node node = new NetInfo.Node();
        node.m_lodRenderDistance = 300f;
        Check(Draw.NodeDistanceOf(node, 300f) == 300f, "with no hidden markings a junction is drawn as the game does it");
        Draw.Swap outer = Draw.Begin(info, Skin(info));
        Draw.HideMarks = true;
        Check(Draw.NodeDistanceOf(node, 300f) > 10000f, "with hidden markings the full model is used, since the simple one has the markings");
        Check((object)Draw.NodeMaterialOf(node, null) == null, "a junction with no material is left alone");
        node.m_directConnect = true;
        Check(Draw.NodeDistanceOf(node, 300f) == 300f, "tracks through a junction are left alone");
        node.m_directConnect = false;
        Check(Draw.NodeDistanceOf(new OtherNode(), 300f) == 300f, "a node that another mod has made its own is left alone");
        Draw.Swap inner = Draw.Held();
        Check(!Draw.HideMarks, "a draw inside the draw starts without it");
        Draw.End(inner);
        Check(Draw.HideMarks, "and the outer one goes on with it");
        Draw.End(outer);
        Check(!Draw.HideMarks, "after the draw nothing more is hidden");
        Check(!Draw.WantsBare(1, NetNode.FlagsLong.End, 0), "the end of a road is never touched");

        Color32[] pixels = new Color32[2 * 100];
        for (int y = 0; y < 100; y++) pixels[2 * y] = pixels[2 * y + 1] = new Color32((byte)(y < 30 ? 255 : y), 0, 0, 255);
        Color32[] covered = Marks.Cover(pixels, 2, 100);
        bool bare = true, kept = true;
        for (int y = 0; y < 100; y++) { bare &= covered[2 * y].r < 100; if (y >= 40) kept &= covered[2 * y + 1].r == y; }
        Check(bare && kept && covered[0].r == 30 && pixels[0].r == 255, "the crossing is covered and the rest of the picture is as it was");

        // What the game's own method is made into. Other mods look for the same reads, so those have to be there still.
        int materials = 0, distances = 0, reads = 0, meshes = 0;
        foreach (MethodInfo m in typeof(NetNode).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic))
        {
            if (m.Name != "RenderInstance") continue;
            List<HarmonyLib.CodeInstruction> made = new List<HarmonyLib.CodeInstruction>(Patches.UseLook(HarmonyLib.PatchProcessor.GetOriginalInstructions(m, null)));
            for (int i = 2; i < made.Count; i++)
            {
                FieldInfo field = made[i].operand as FieldInfo;
                if (field != null && field.Name == "m_nodeMaterial") reads++;
                if (field != null && field.Name == "m_nodeMesh") meshes++;
                MethodInfo called = made[i].operand as MethodInfo;
                if (called == null || called.DeclaringType != typeof(Draw)) continue;
                bool pair = made[i - 2].opcode == System.Reflection.Emit.OpCodes.Dup && made[i - 1].opcode == System.Reflection.Emit.OpCodes.Ldfld;
                if (called.Name == "NodeMaterialOf" && pair && ((FieldInfo)made[i - 1].operand).Name == "m_nodeMaterial") materials++;
                if (called.Name == "NodeDistanceOf" && pair && ((FieldInfo)made[i - 1].operand).Name == "m_lodRenderDistance") distances++;
            }
            ParameterInfo[] given = m.GetParameters();
            foreach (ParameterInfo p in typeof(Patches).GetMethod("BeforeNodeDraw").GetParameters())
                Check(p.Name == "__state" || Array.Exists(given, delegate(ParameterInfo g) { return g.Name == p.Name && g.ParameterType == p.ParameterType; }), "the game's node draw has " + p.Name);
        }
        string wrong = null;
        try
        {
            HarmonyLib.Harmony harmony = new HarmonyLib.Harmony("CS1_Skins.test");
            foreach (MethodInfo m in typeof(NetNode).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic))
            {
                if (m.Name != "RenderInstance") continue;
                MethodInfo made = harmony.Patch(m, new HarmonyLib.HarmonyMethod(typeof(Patches).GetMethod("BeforeNodeDraw")), null, new HarmonyLib.HarmonyMethod(typeof(Patches).GetMethod("UseLook")), new HarmonyLib.HarmonyMethod(typeof(Patches).GetMethod("AfterDrawFinal")));
                System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(made.MethodHandle);
            }
            harmony.UnpatchAll("CS1_Skins.test");
        }
        catch (Exception e) { wrong = e.ToString(); }
        Check(wrong == null, "the changed node draw can be put into the game and compiled: " + wrong);
        Check(materials == 4 && distances == 4, "all four places where the game draws a node ask for its material: " + materials + ", " + distances);
        Check(reads == 4 && meshes == 4, "what the game reads is still there for other mods: " + reads + ", " + meshes);
    }

    private sealed class OtherNode : NetInfo.Node { }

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

// The classes of Network Skins, with the names and the order of fields it saves with.
namespace NetworkSkins.Skins.Serialization
{
    public class NetworkSkinDataContainer : ColossalFramework.IO.IDataContainer
    {
        public void Serialize(ColossalFramework.IO.DataSerializer s)
        {
            s.WriteInt32(1);
            s.WriteUniqueString("Basic Road Bridge");
            s.WriteInt32(8);
            s.WriteUInt8(1); s.WriteUInt8(2);
            s.WriteUInt8(2); s.WriteUInt8(9); s.WriteUInt8(8); s.WriteUInt8(7); s.WriteUInt8(255);
            s.WriteUInt8(3); s.WriteUniqueString("Old Light"); s.WriteFloat(24f);
            s.WriteUInt8(4); s.WriteInt32(2); s.WriteUniqueString("Old Tree"); s.WriteFloat(12f);
            s.WriteUInt8(5); s.WriteInt32(1); s.WriteUniqueString(null);
            s.WriteUInt8(6); s.WriteUniqueString("Old Wire");
            s.WriteUInt8(7); s.WriteBool(true); for (int i = 0; i < 5; i++) s.WriteBool(false); s.WriteBool(true);
            s.WriteUInt8(20); s.WriteUniqueString("<data />");
            s.WriteInt32(36864);
            for (int i = 0; i < 36864; i++) s.WriteUInt16(i == 36863 ? 1u : 0u);
            s.WriteInt32(32768);
            for (int i = 0; i < 32768; i++) s.WriteUInt16(i == 32767 ? 1u : 0u);
        }

        public void Deserialize(ColossalFramework.IO.DataSerializer s) { }
        public void AfterDeserialize(ColossalFramework.IO.DataSerializer s) { }
    }

    public static class ModifierDataSerializer
    {
        public class Data : ColossalFramework.IO.IDataContainer
        {
            public void Serialize(ColossalFramework.IO.DataSerializer s) { s.WriteInt32(1); s.WriteUInt8(6); s.WriteUniqueString("Old Wire"); }
            public void Deserialize(ColossalFramework.IO.DataSerializer s) { }
            public void AfterDeserialize(ColossalFramework.IO.DataSerializer s) { }
        }
    }
}

namespace NetworkSkins.Data
{
    public class SegmentData : ColossalFramework.IO.IDataContainer
    {
        public void Serialize(ColossalFramework.IO.DataSerializer s) { s.WriteInt32(8); s.WriteSharedString("First Light"); }
        public void Deserialize(ColossalFramework.IO.DataSerializer s) { }
        public void AfterDeserialize(ColossalFramework.IO.DataSerializer s) { }
    }
}
