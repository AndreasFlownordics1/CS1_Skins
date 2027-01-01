using System.Collections.Generic;
using ColossalFramework;
using ColossalFramework.Plugins;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>Starts and stops the mod in a city, and keeps the panel and the tool together.</summary>
    public static class Controller
    {
        public static bool Running, Waiting;
        public static Look CopySkin;
        public static ushort Hover, Chosen;
        public static bool Pipette, Pasting;
        /// <summary>The look that Paste gives to a road, or null when nothing is copied. An empty one is the game's own look.</summary>
        public static List<Part> Copied;
        private static NetInfo _copiedFrom;
        public static int Page;
        public static string Search = "";
        private static GameObject _host;
        private static Panel _panel;
        private static UIButton _button;
        private static UILabel _wait;
        private static UiKit _kit;
        private static SkinTool _tool;
        private static NetInfo _prefab;
        private static bool _held, _dragged;
        private static Vector3 _dragFrom, _dragStart;
        private static bool _hasButton;
        private static float _buttonX, _buttonY;
        private static System.Reflection.FieldInfo _upgradeField;

        public static void Begin()
        {
            Stop();
            MakeHost();
            if (OldOn())
            {
                Waiting = true;
                MakeWait();
                Mod.Log("Network Skins is on, so Skins waits.");
                return;
            }
            Waiting = false;
            if (!Manager.Ready) Manager.Open();
            CityData.LoadPending();
            Patches.Install();
            Compat.Start();
            MakeButton();
            Running = true;
            Mod.Log("Ready.");
        }

        public static void Stop()
        {
            Running = false;
            Waiting = false;
            CopySkin = null;
            Hover = Chosen = 0;
            Pipette = Pasting = false;
            Copied = null;
            _copiedFrom = null;
            if (_panel != null) { _panel.Destroy(); _panel = null; }
            _prefab = null;
            if (_button != null) { Object.Destroy(_button.gameObject); _button = null; }
            if (_wait != null) { Object.Destroy(_wait.gameObject); _wait = null; }
            if (_kit != null) { _kit.Destroy(); _kit = null; }
            if (_tool != null) { Object.Destroy(_tool); _tool = null; }
            if (_host != null) { Object.Destroy(_host); _host = null; }
            Patches.Remove();
            Manager.Close();
            Lists.Forget();
            Pictures.Forget();
            Marks.Forget();
        }

        public static void Toggle()
        {
            if (!Running) return;
            if (_panel == null) _panel = new Panel();
            _panel.Show(!_panel.Visible);
            if (!_panel.Visible) UseTool(false);
        }

        public static void UseTool(bool on)
        {
            ToolController tools = ToolsModifierControl.toolController;
            if (_tool == null || tools == null) return;
            if (!on && tools.CurrentTool == _tool)
            {
                DefaultTool idle = ToolsModifierControl.GetTool<DefaultTool>();
                if (idle != null) tools.CurrentTool = idle;
            }
        }

        public static bool PanelOpen { get { return _panel != null && _panel.Visible; } }

        public static void Click(ushort segment)
        {
            if (segment == 0) return;
            if (Pipette)
            {
                CopyFrom(segment);
                Pipette = false;
                if (_panel != null) _panel.Refresh();
                return;
            }
            if (Pasting) Paste(segment);
            Chosen = segment;
            // So that a road tool counts as a new choice afterwards, also for the same road as before.
            _prefab = null;
            if (_panel != null) _panel.Refresh();
        }

        /// <summary>Copies the look of one segment onto the chosen segment, or keeps it for the next upgrade.</summary>
        public static void CopyFrom(ushort segment)
        {
            if (segment == 0 || !NetManager.exists) return;
            NetInfo info = Singleton<NetManager>.instance.m_segments.m_buffer[segment].Info;
            Look look = Manager.Segment(segment);
            List<Part> parts = look != null ? Part.CopyList(look.Parts) : new List<Part>();
            Copied = Part.CopyList(parts);
            _copiedFrom = info;
            ushort target = Chosen;
            if (target != 0 && target != segment)
            {
                NetInfo there = Singleton<NetManager>.instance.m_segments.m_buffer[target].Info;
                if (Kinds.SameFamily(there, info))
                {
                    Manager.ApplyToSegment(target, parts);
                    return;
                }
            }
            Manager.SetActive(info, parts);
            Chosen = segment;
        }

        /// <summary>Remembers the look the panel shows. False when no road is chosen.</summary>
        public static bool Copy()
        {
            NetInfo info = CurrentInfo();
            if (info == null) return false;
            Copied = CurrentParts();
            _copiedFrom = info;
            return true;
        }

        public static void StartPasting(bool on)
        {
            Pasting = on && Copied != null;
            Pipette = false;
            if (Pasting) PutRoadToolAway();
        }

        public static void StartPipette()
        {
            Pipette = true;
            Pasting = false;
            PutRoadToolAway();
        }

        /// <summary>A click with a road tool builds or upgrades, and never reaches this mod.</summary>
        private static void PutRoadToolAway()
        {
            if (ToolsModifierControl.toolController != null && ToolsModifierControl.toolController.CurrentTool is NetTool) ToolsModifierControl.SetTool<DefaultTool>();
        }

        private static void Paste(ushort segment)
        {
            if (Copied == null || !NetManager.exists) return;
            NetInfo there = Singleton<NetManager>.instance.m_segments.m_buffer[segment].Info;
            Look look = Manager.Segment(segment);
            Manager.ApplyToSegment(segment, Pasted(Copied, look != null ? look.Parts : null, Kinds.SameFamily(there, _copiedFrom)));
        }

        /// <summary>What other mods have stored in a look is about one kind of road, so another kind keeps its own.</summary>
        public static List<Part> Pasted(List<Part> copied, List<Part> own, bool sameRoad)
        {
            List<Part> parts = Part.CopyList(copied);
            if (sameRoad) return parts;
            parts.RemoveAll(delegate(Part p) { return p.Kind == PartKind.Custom; });
            if (own != null) foreach (Part p in own) if (p.Kind == PartKind.Custom) parts.Add(p.Copy());
            return parts;
        }

        public static void Apply(List<Part> parts)
        {
            NetInfo info = CurrentInfo();
            if (info != null) Manager.SetActive(info, parts);
            if (Chosen != 0) Manager.ApplyToSegment(Chosen, parts);
            if (_panel != null) _panel.Refresh();
        }

        public static List<Part> CurrentParts()
        {
            if (Chosen != 0)
            {
                Look look = Manager.Segment(Chosen);
                return look != null ? Part.CopyList(look.Parts) : new List<Part>();
            }
            return Manager.ActiveOf(CurrentInfo());
        }

        public static NetInfo CurrentInfo()
        {
            if (Chosen != 0 && NetManager.exists) return Singleton<NetManager>.instance.m_segments.m_buffer[Chosen].Info;
            return _prefab;
        }

        public static void Replace(byte kind, int number, string name, float distance)
        {
            List<Part> parts = CurrentParts();
            for (int i = parts.Count - 1; i >= 0; i--)
                if (parts[i].Kind == kind && (kind != PartKind.Tree && kind != PartKind.Pillar || parts[i].Number == number))
                    parts.RemoveAt(i);
            if (name != "" || kind == PartKind.Light || kind == PartKind.Pillar || kind == PartKind.Tree || kind == PartKind.Catenary)
            {
                if (kind == PartKind.Light) parts.Add(Part.LightOf(name, distance));
                else if (kind == PartKind.Tree) parts.Add(Part.TreeOf(number, name, distance));
                else if (kind == PartKind.Pillar) parts.Add(Part.PillarOf(number, name));
                else if (kind == PartKind.Catenary) parts.Add(Part.CatenaryOf(name));
            }
            Apply(parts);
        }

        /// <summary>Sets how far apart the lights or the trees stand. The road keeps the light or tree it already has.</summary>
        public static void SetDistance(byte kind, int number, float distance)
        {
            if (kind != PartKind.Light && kind != PartKind.Tree) return;
            if (CurrentInfo() == null) return;
            if (distance < 2f) distance = 2f;
            if (distance > 100f) distance = 100f;
            List<Part> parts = CurrentParts();
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i].Kind != kind || parts[i].Number != number) continue;
                if (parts[i].Name == null) return;
                if (parts[i].Distance == distance) return;
                parts[i].Distance = distance;
                Apply(parts);
                return;
            }
            NetInfo info = CurrentInfo();
            if (kind == PartKind.Light)
            {
                PropInfo light = Kinds.DefaultLight(info);
                if (light == null) return;
                parts.Add(Part.LightOf(light.name, distance));
            }
            else
            {
                TreeInfo tree = Kinds.DefaultTree(info, number);
                if (tree == null) return;
                parts.Add(Part.TreeOf(number, tree.name, distance));
            }
            Apply(parts);
        }

        public static void Default(byte kind, int number)
        {
            List<Part> parts = CurrentParts();
            for (int i = parts.Count - 1; i >= 0; i--)
                if (parts[i].Kind == kind && (kind != PartKind.Tree && kind != PartKind.Pillar || parts[i].Number == number))
                    parts.RemoveAt(i);
            Apply(parts);
        }

        public static void ResetNetwork()
        {
            NetInfo info = CurrentInfo();
            if (info == null) return;
            Manager.SetActive(info, null);
            if (Chosen != 0) Manager.ApplyToSegment(Chosen, new List<Part>());
            if (_panel != null) _panel.Refresh();
        }

        public static bool OldOn()
        {
            foreach (PluginManager.PluginInfo p in PluginManager.instance.GetPluginsInfo())
            {
                if (!p.isEnabled) continue;
                if (p.publishedFileID.AsUInt64 == 3702700108 || p.publishedFileID.AsUInt64 == 1758376843) return true;
                foreach (System.Reflection.Assembly a in p.GetAssemblies())
                    if (a.GetName().Name == "NetworkSkins" && a.GetType("NetworkSkins.NetworkSkinsMod") != null)
                        return true;
            }
            return false;
        }

        private static void MakeHost()
        {
            _host = new GameObject("CS1_Skins");
            Object.DontDestroyOnLoad(_host);
            _host.AddComponent<Host>();
            if (ToolsModifierControl.toolController != null)
                _tool = ToolsModifierControl.toolController.gameObject.AddComponent<SkinTool>();
        }

        private static void MakeButton()
        {
            const float wide = 86, high = 32;
            _kit = new UiKit(1f);
            _button = _kit.Root<UIButton>("CS1_Skins_Button", wide, high);
            _kit.Style(_button, Text.Name, 13);
            _button.normalBgSprite = _button.hoveredBgSprite = _button.pressedBgSprite = _button.focusedBgSprite = UiKit.Box;
            _button.color = _button.focusedColor = UiKit.Ground;
            _button.hoveredColor = _button.pressedColor = UiKit.Raise;
            UiKit.Ink(_button, UiKit.Light);
            _kit.Inset(_button, 24, 0);
            _kit.Shape(_button, UiKit.Logo, UiKit.Accent, 7, (high - UiKit.IconSize) / 2, UiKit.IconSize, UiKit.IconSize);
            _button.tooltip = Text.OpenTip;
            _button.eventMouseDown += delegate { _dragFrom = Input.mousePosition; _dragStart = _button.relativePosition; _held = true; _dragged = false; };
            UiKit.OnClick(_button, delegate { if (!_dragged) Toggle(); });
            ReadButton();
            PlaceButton();
        }

        private static void MakeWait()
        {
            _kit = new UiKit(1f);
            _wait = _kit.Root<UILabel>("CS1_Skins_Wait", 360, 32);
            _wait.atlas = _kit.Atlas;
            _wait.font = UIView.GetAView().defaultFont;
            _wait.text = Text.Waiting;
            _wait.textScale = 0.8f;
            _wait.textColor = UiKit.Light;
            _wait.textAlignment = UIHorizontalAlignment.Center;
            _wait.verticalAlignment = UIVerticalAlignment.Middle;
            _wait.padding = new RectOffset(8, 8, 0, 0);
            _wait.backgroundSprite = UiKit.Box;
            _wait.color = UiKit.Ground;
            PlaceWait();
        }

        private static void PlaceButton()
        {
            if (_button == null || _kit == null) return;
            Vector2 screen = UIView.GetAView().GetScreenResolution();
            Vector2 at = _hasButton ? new Vector2(_buttonX, _buttonY) : new Vector2(screen.x - 500, 16);
            _kit.Move(_button, at, screen);
        }

        private static void ReadButton()
        {
            try
            {
                string path = System.IO.Path.Combine(ColossalFramework.IO.DataLocation.localApplicationData, "CS1_Skins-button.txt");
                if (!System.IO.File.Exists(path)) return;
                string[] bits = System.IO.File.ReadAllText(path).Split(',');
                if (bits.Length != 2) return;
                _buttonX = float.Parse(bits[0], System.Globalization.CultureInfo.InvariantCulture);
                _buttonY = float.Parse(bits[1], System.Globalization.CultureInfo.InvariantCulture);
                _hasButton = true;
            }
            catch (System.Exception) { _hasButton = false; }
        }

        private static void SaveButton()
        {
            try
            {
                string path = System.IO.Path.Combine(ColossalFramework.IO.DataLocation.localApplicationData, "CS1_Skins-button.txt");
                System.IO.File.WriteAllText(path, _buttonX.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + _buttonY.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            catch (System.Exception) { }
        }

        private static void TickButton()
        {
            if (_button == null || _kit == null) return;
            if (!_held) { UiKit.Settle(_button); return; }
            Vector2 screen = UIView.GetAView().GetScreenResolution();
            Vector3 moved = Input.mousePosition - _dragFrom;
            if (moved.sqrMagnitude > 64f) _dragged = true;
            if (_dragged) _kit.Move(_button, new Vector2(_dragStart.x + moved.x * screen.x / Screen.width, _dragStart.y - moved.y * screen.y / Screen.height), screen);
            if (Input.GetMouseButton(0)) return;
            _held = false;
            if (!_dragged) return;
            _hasButton = true;
            _buttonX = _button.relativePosition.x;
            _buttonY = _button.relativePosition.y;
            SaveButton();
        }

        /// <summary>Leaves the road tools alone. A chosen look is kept for the next upgrade or new segment.</summary>
        public static void Watch()
        {
            if (!PanelOpen || ToolsModifierControl.toolController == null) return;
            if (Chosen != 0 && (Singleton<NetManager>.instance.m_segments.m_buffer[Chosen].m_flags & NetSegment.Flags.Created) == NetSegment.Flags.None)
            {
                Chosen = 0;
                if (_panel != null) _panel.Refresh();
            }
            ToolBase current = ToolsModifierControl.toolController.CurrentTool;
            NetTool net = current as NetTool;
            if (net != null)
            {
                NetInfo prefab = net.m_prefab;
                ushort upgrade = net.m_mode == NetTool.Mode.Upgrade ? UpgradeSegment(net) : (ushort)0;
                bool stopped = Pasting || Pipette;
                Pasting = Pipette = false;
                bool changed = stopped || prefab != _prefab || (upgrade != 0 && Chosen != upgrade);
                // The panel is about the road in the tool now, and no longer about the segment that was clicked.
                if (prefab != _prefab) Chosen = 0;
                _prefab = prefab;
                if (upgrade != 0) Chosen = upgrade;
                if (changed && _panel != null) _panel.Refresh();
                return;
            }
            if (current != null && !(current is DefaultTool)) return;
            if (Input.GetMouseButtonDown(0) && !UIView.IsInsideUI()) Click(SkinTool.Pick());
        }

        private static ushort UpgradeSegment(NetTool net)
        {
            if (_upgradeField == null) _upgradeField = typeof(NetTool).GetField("m_upgradeSegment", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (_upgradeField == null) return 0;
            object value = _upgradeField.GetValue(net);
            return value is ushort ? (ushort)value : (ushort)0;
        }

        private static void PlaceWait()
        {
            if (_wait == null) return;
            Vector2 screen = UIView.GetAView().GetScreenResolution();
            UiKit.Stand(_wait, new Vector2(screen.x - 500, 16));
        }

        /// <summary>Keeps the open button on whole pixels while the city is running.</summary>
        public class Host : MonoBehaviour
        {
            private void Update()
            {
                if (_kit != null && _kit.Outdated)
                {
                    if (Waiting) { if (_wait != null) { Object.Destroy(_wait.gameObject); _wait = null; } _kit.Destroy(); _kit = null; MakeWait(); }
                    else { if (_button != null) { Object.Destroy(_button.gameObject); _button = null; } _kit.Destroy(); _kit = null; MakeButton(); }
                    return;
                }
                TickButton();
                if (_wait != null) UiKit.Settle(_wait);
                Watch();
                if (_panel != null) _panel.Tick();
            }
        }
    }
}
