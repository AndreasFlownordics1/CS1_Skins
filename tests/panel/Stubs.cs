using System.Collections.Generic;
using System.IO;
using ColossalFramework.UI;
using UnityEngine;

// These stand in for the game's own classes and for the parts of the mod that need a city. Only what the panel reads is here.

public class PrefabInfo { public string name; public UITextureAtlas m_Atlas; public string m_Thumbnail; }
public class BuildingInfo : PrefabInfo { }
public class PropInfo : PrefabInfo { }
public class TreeInfo : PrefabInfo { }
public class NetInfo : PrefabInfo { }

namespace CS1Skins
{
    /// <summary>A mouse the test moves and presses. It hides Unity's class of the same name from the panel.</summary>
    public static class Input
    {
        public static Vector3 mousePosition;
        public static bool Left;
        public static float Wheel;
        public static bool GetKey(KeyCode key) { return false; }
    }

    /// <summary>Hands the same mouse to the game's own interface code.</summary>
    public class TestMouse : MonoBehaviour, IInputTranslator
    {
        private bool _was, _is;
        private void Update() { _was = _is; _is = Input.Left; }
        public bool GetKeyDown(KeyCode key) { return false; }
        public bool GetKeyUp(KeyCode key) { return false; }
        public float GetAxis(string axis) { return axis == "Mouse ScrollWheel" ? Input.Wheel : 0f; }
        public Vector2 GetMousePosition() { return Input.mousePosition; }
        public bool GetMouseButton(int button) { return button == 0 && _is; }
        public bool GetMouseButtonDown(int button) { return button == 0 && _is && !_was; }
        public bool GetMouseButtonUp(int button) { return button == 0 && !_is && _was; }
    }

    /// <summary>One chosen road that keeps what the panel puts on it.</summary>
    public static class Controller
    {
        public static bool Pipette, Pasting;
        public static List<Part> Copied;
        public static bool Copy() { Copied = CurrentParts(); return true; }
        public static void StartPasting(bool on) { Pasting = on; Pipette = false; }
        public static void StartPipette() { Pipette = true; Pasting = false; }
        public static ushort Chosen = 1;
        public static string Search = "";
        public static Panel Panel;
        public static int Applied;
        public static List<Part> Parts = new List<Part>();
        private static readonly NetInfo Road = new NetInfo { name = "Two-Lane One-Way Road" };
        public static NetInfo CurrentInfo() { return Road; }
        public static List<Part> CurrentParts() { return Part.CopyList(Parts); }
        public static void Apply(List<Part> parts) { Parts = parts; Applied++; Panel.Refresh(); }
        public static void Default(byte kind, int number) { Parts.RemoveAll(delegate(Part p) { return p.Kind == kind; }); Panel.Refresh(); }
        public static void Replace(byte kind, int number, string name, float distance)
        {
            Parts.RemoveAll(delegate(Part p) { return p.Kind == kind && (kind != PartKind.Tree && kind != PartKind.Pillar || p.Number == number); });
            Parts.Add(new Part { Kind = kind, Number = number, Name = name, Distance = distance });
            Panel.Refresh();
        }
        public static void SetDistance(byte kind, int number, float distance)
        {
            foreach (Part p in Parts) if (p.Kind == kind && p.Number == number) p.Distance = distance;
            Panel.Refresh();
        }
        public static void ResetNetwork() { Parts.Clear(); Panel.Refresh(); }
        public static void UseTool(bool on) { }
    }

    public static class Kinds
    {
        public static PropInfo DefaultLight(NetInfo info) { return null; }
        public static TreeInfo DefaultTree(NetInfo info, int side) { return null; }
        public static float DefaultLightDistance(NetInfo info) { return 40f; }
        public static float DefaultTreeDistance(NetInfo info, int side) { return 12f; }
    }

    public static class Lists
    {
        private static readonly List<BuildingInfo> All = new List<BuildingInfo>();
        public static List<BuildingInfo> Pillars()
        {
            if (All.Count == 0)
                if (Real) All.AddRange(Read<BuildingInfo>("Building", null));
                else for (int i = 1; i < 3000; i++) All.Add(new BuildingInfo { name = "JPR " + i.ToString(i < 100 ? "00" : "0000") + (i % 2 == 0 ? " Narrow Two-Way Edge Lines 6m Columns" : " One-Way 4m Pier") });
            return All;
        }
        public static List<PropInfo> Lights() { return Read<PropInfo>("Prop", false); }
        public static List<TreeInfo> Trees() { return Read<TreeInfo>("Tree", null); }
        public static List<PropInfo> Catenaries() { return Read<PropInfo>("Prop", true); }
        public static bool HasPicture(PrefabInfo info) { return info.m_Atlas != null; }

        /// <summary>True when pictures are taken for people to look at. Then the lists hold the game's own things.</summary>
        public static bool Real;
        private static UITextureAtlas _atlas;

        /// <summary>What pictures.py found in the game. Only what has a picture, because the mod can only take the others in the game.</summary>
        private static List<T> Read<T>(string kind, bool? wire) where T : PrefabInfo, new()
        {
            List<T> all = new List<T>();
            if (!Real) return all;
            const string folder = @"..\panel-parts\";
            Texture2D sheet = null;
            if (_atlas == null)
            {
                sheet = new Texture2D(2, 2, TextureFormat.ARGB32, false);
                sheet.LoadImage(File.ReadAllBytes(folder + "things.png"));
                _atlas = ScriptableObject.CreateInstance<UITextureAtlas>();
                _atlas.material = new Material(Shader.Find("UI/Default UI Shader"));
                _atlas.material.mainTexture = sheet;
            }
            else sheet = (Texture2D)_atlas.material.mainTexture;
            foreach (string line in File.ReadAllLines(folder + "things.txt"))
            {
                string[] w = line.Split('|');
                int place = int.Parse(w[4]), wide = int.Parse(w[5]), high = int.Parse(w[6]);
                if (w[0] != kind || place < 0 || w[1].StartsWith("Empty")) continue;
                string low = w[1].ToLower();
                if (wire != null && wire != (low.Contains("powerline") || low.Contains("tram pole"))) continue;
                if (_atlas[w[1]] == null)
                    _atlas.AddSprite(new UITextureAtlas.SpriteInfo { name = w[1], texture = sheet, border = new RectOffset(), region = new Rect(place % 36 * 112f / sheet.width, (sheet.height - place / 36 * 103f - high) / sheet.height, (float)wide / sheet.width, (float)high / sheet.height) });
                all.Add(new T { name = w[2].Trim(), m_Thumbnail = w[1], m_Atlas = _atlas });
            }
            all.Sort(delegate(T a, T b) { return string.CompareOrdinal(a.name, b.name); });
            return all;
        }
        public static string Title(PrefabInfo info) { return info.name; }
    }

    public static class Pictures
    {
        public static readonly Color32 Backdrop = new Color32(108, 138, 170, 255);
        private static readonly Dictionary<PrefabInfo, Texture2D> Taken = new Dictionary<PrefabInfo, Texture2D>();
        public static bool Known(PrefabInfo info) { return Taken.ContainsKey(info); }
        public static Texture2D Of(PrefabInfo info) { return Taken[info]; }
        public static void Take(PrefabInfo info, int size) { Taken[info] = Texture2D.whiteTexture; }
        private static readonly Dictionary<PrefabInfo, Texture2D> Large = new Dictionary<PrefabInfo, Texture2D>();
        public static bool LargeKnown(PrefabInfo info) { return Large.ContainsKey(info); }
        public static Texture2D LargeOf(PrefabInfo info) { return Large[info]; }
        // Without the game there is no model, and then the panel shows the small picture that comes with the asset.
        public static void TakeLarge(PrefabInfo info, int size) { Large[info] = Lists.Real ? null : Texture2D.whiteTexture; }
    }
}

namespace ColossalFramework.IO { }
