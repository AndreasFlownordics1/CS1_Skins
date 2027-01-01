using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>Moves the window in whole screen pixels.</summary>
    public class Grip : UIDragHandle
    {
        private Vector3 _mouse, _from;

        protected override void OnMouseDown(UIMouseEventParameter p)
        {
            base.OnMouseDown(p);
            _mouse = Input.mousePosition;
            _from = target.transform.position;
        }

        protected override void OnMouseMove(UIMouseEventParameter p)
        {
            p.Use();
            if ((p.buttons & UIMouseButton.Left) == 0) return;
            Camera camera = GetUIView().uiCamera;
            target.transform.position = _from + camera.ScreenToWorldPoint(Input.mousePosition) - camera.ScreenToWorldPoint(_mouse);
        }
    }

    /// <summary>The Skins window. Pillars and lights come first.</summary>
    public class Panel
    {
        public const float Width = 420, Height = 560, Pad = 16;
        private readonly UiKit _kit;
        private readonly UIPanel _root;
        private readonly UILabel _title, _help, _distanceName, _distanceValue;
        private readonly UITextField _search;
        private readonly UIPanel _list;
        private readonly Mixer _mixer;
        private readonly UIButton[] _tabs = new UIButton[7];
        private readonly UIButton _pipette, _less, _more;
        private readonly UISlider _distance;
        private readonly UISlicedSprite _track;
        private readonly string[] _pages = { Text.Pillars, Text.Lights, Text.Trees, Text.Wires, Text.Ground, Text.Color, Text.Decor };
        private int _page;
        private int _treeSide;
        private bool _treeAll;
        private int _pillarType;
        private bool _found, _filling, _settingDistance;
        private float _scroll, _content, _listHigh = 360;
        private const int Shown = 80;
        private const float RowHigh = 44, PictureSize = 40;
        private readonly List<Waiting> _waiting = new List<Waiting>();
        private const float DistanceMin = 2f, DistanceMax = 100f;

        /// <summary>A place in the list where a picture is still to be taken.</summary>
        private class Waiting
        {
            public UIButton Row;
            public PrefabInfo Info;
        }

        public bool Visible { get { return _root.isVisible; } }

        public Panel()
        {
            _kit = new UiKit(1f);
            _root = _kit.Root<UIPanel>("CS1_Skins_Window", Width, Height);
            _root.isVisible = false;
            _root.canFocus = true;
            _kit.Shape(_root, UiKit.Shadow, new Color(0f, 0f, 0f, 0.66f), -UiKit.ShadowSize, 8 - UiKit.ShadowSize, Width + 2 * UiKit.ShadowSize, Height + 2 * UiKit.ShadowSize);
            _kit.Shape(_root, UiKit.Sheet, UiKit.Ground, 0, 0, Width, Height);
            UIPanel head = _kit.Area(_root, 0, 0, Width, 36);
            head.AddUIComponent<Grip>().target = _root;
            _title = _kit.Label(_root, Text.Name, 16, true, UiKit.Light, Pad, 8, 200, 22, UIHorizontalAlignment.Left);
            _kit.Button(_root, Text.Close, 12, Width - 70, 8, 54, 22, delegate { Show(false); Controller.UseTool(false); });
            for (int i = 0; i < _pages.Length; i++)
            {
                int page = i;
                _tabs[i] = _kit.Button(_root, _pages[i], 11, Pad + i * 54, 40, 52, 22, delegate { _page = page; _scroll = 0; Refresh(); });
            }
            _help = _kit.Label(_root, Text.PickSegment, 12, false, UiKit.Soft, Pad, 68, Width - 2 * Pad, 20, UIHorizontalAlignment.Left);
            _mixer = new Mixer(_kit);
            Controller.Search = "";
            _search = _kit.Field(_root, Text.Search, 12, Pad, 90, Width - 2 * Pad, 24);
            _search.eventTextChanged += delegate { Search(); };
            _search.eventTextCancelled += delegate { Search(); };
            _distanceName = _kit.Label(_root, Text.Distance, 12, false, UiKit.Soft, Pad, 118, 80, 18, UIHorizontalAlignment.Left);
            _distanceValue = _kit.Label(_root, "", 12, false, UiKit.Light, Width - Pad - 40, 118, 40, 18, UIHorizontalAlignment.Right);
            _less = _kit.IconButton(_root, UiKit.Less, Pad, 136, delegate { NudgeDistance(-1); });
            _more = _kit.IconButton(_root, UiKit.More, Width - Pad - UiKit.IconSize, 136, delegate { NudgeDistance(1); });
            float trackLeft = Pad + UiKit.IconSize + 8, trackWide = Width - 2 * Pad - 2 * UiKit.IconSize - 16;
            _track = _kit.Shape(_root, UiKit.Bar, UiKit.Line, trackLeft, 146, trackWide, 2);
            _distance = UiKit.Add<UISlider>(_root);
            _distance.atlas = _kit.Atlas;
            _kit.Put(_distance, trackLeft, 136, trackWide, 22);
            _distance.minValue = DistanceMin;
            _distance.maxValue = DistanceMax;
            _distance.stepSize = 1f;
            _distance.scrollWheelAmount = 1f;
            UISlicedSprite thumb = _kit.Shape(_distance, UiKit.Dot, UiKit.Light, 0, 3, 16, 16);
            _distance.thumbObject = thumb;
            _distance.eventValueChanged += delegate(UIComponent c, float value)
            {
                if (_settingDistance) return;
                _distanceValue.text = Mathf.RoundToInt(value).ToString();
            };
            _distance.eventMouseUp += delegate { ApplyDistance(_distance.value); };
            _distance.eventMouseWheel += delegate { ApplyDistance(_distance.value); };
            ShowDistance(false);
            _list = _kit.Area(_root, Pad, 120, Width - 2 * Pad, 360);
            _list.autoLayout = false;
            _list.clipChildren = true;
            _list.eventMouseWheel += Scroll;
            _root.eventMouseWheel += Scroll;
            _pipette = _kit.Button(_root, Text.Pipette, 12, Pad, Height - 64, 80, 24, delegate { Controller.Pipette = true; Refresh(); });
            _kit.Button(_root, Text.Reset, 12, Pad + 88, Height - 64, 80, 24, delegate { Controller.ResetNetwork(); });
            _kit.Button(_root, Text.None, 12, Pad + 176, Height - 64, 70, 24, ChooseNone);
            _kit.Button(_root, Text.Default, 12, Pad + 254, Height - 64, 80, 24, ChooseDefault);
            UiKit.Stand(_root, new Vector2(80, 80));
        }

        public void Show(bool on)
        {
            if (!on && _search.hasFocus) _search.Unfocus();
            _root.isVisible = on;
            if (on) Refresh();
        }

        public void Refresh()
        {
            NetInfo info = Controller.CurrentInfo();
            if (Controller.Pipette) _help.text = Text.PipetteHelp;
            else if (info == null) _help.text = Text.PickSegment;
            else if (Controller.Chosen == 0) _help.text = Lists.Title(info) + ". " + Text.ApplyByRoad;
            else _help.text = Lists.Title(info);
            UiKit.Choose(_pipette, Controller.Pipette);
            for (int i = 0; i < _tabs.Length; i++) UiKit.Choose(_tabs[i], i == _page);
            Fill();
        }

        public void Destroy()
        {
            UnityEngine.Object.Destroy(_root.gameObject);
            _kit.Destroy();
        }

        private void Fill()
        {
            if (_filling || _list == null) return;
            _filling = true;
            try
            {
                PlaceList();
                ClearList();
                float y = 0;
                _found = false;
                // Only the lists of assets can be searched.
                _search.parent.isVisible = _page < 4;
                if (_page == 0) y = FillPillars(y);
                else if (_page == 1) y = FillLights(y);
                else if (_page == 2) y = FillTrees(y);
                else if (_page == 3) y = FillWires(y);
                else if (_page == 4) y = FillGround(y);
                else if (_page == 5) y = FillColor(y);
                else y = FillDecor(y);
                if (_page < 4 && Searching() && !_found) _kit.Label(_list, Text.NothingFound, 12, false, UiKit.Soft, 4, y + 6, Width - 2 * Pad - 8, 20, UIHorizontalAlignment.Left);
                _content = y;
                float most = Mathf.Max(0, _content - _listHigh);
                if (_scroll > most) _scroll = most;
                for (int i = 0; i < _list.components.Count; i++)
                    _list.components[i].relativePosition += new Vector3(0, -_scroll * _kit.Scale);
            }
            finally { _filling = false; }
        }

        /// <summary>Takes one missing picture in each frame, and only of what the player can see in the list.</summary>
        public void Tick()
        {
            if (!Visible) return;
            for (int i = 0; i < _waiting.Count; i++)
            {
                UIButton row = _waiting[i].Row;
                float top = row.relativePosition.y;
                if (top + row.height < 0 || top > _list.height) continue;
                PrefabInfo info = _waiting[i].Info;
                _waiting.RemoveAt(i);
                if (!Pictures.Known(info)) Pictures.Take(info, Mathf.RoundToInt((PictureSize - 2) * _kit.Scale));
                ShowTaken(row, info);
                return;
            }
        }

        private void ShowTaken(UIButton row, PrefabInfo info)
        {
            Texture2D picture = Pictures.Of(info);
            if (picture == null) return;
            Backdrop(row);
            UITextureSprite sprite = UiKit.Add<UITextureSprite>(row);
            sprite.texture = picture;
            sprite.isInteractive = false;
            _kit.Put(sprite, 3, (RowHigh - PictureSize) / 2f + 1, PictureSize - 2, PictureSize - 2);
        }

        /// <summary>Many pictures are dark and have nothing behind them, so they would be lost on the dark window.</summary>
        private void Backdrop(UIButton row)
        {
            _kit.Shape(row, UiKit.Box, Pictures.Backdrop, 2, (RowHigh - PictureSize) / 2f, PictureSize, PictureSize);
        }

        private void Scroll(UIComponent c, UIMouseEventParameter e)
        {
            if (_distance.isVisible && (_distance.containsMouse || _less.containsMouse || _more.containsMouse)) return;
            float most = Mathf.Max(0, _content - _listHigh);
            _scroll = Mathf.Clamp(_scroll - e.wheelDelta * 48f, 0, most);
            Fill();
            e.Use();
        }

        /// <summary>Unity takes a destroyed object off the list only at the end of the frame, so the children have to be taken off first.</summary>
        private void ClearList()
        {
            _waiting.Clear();
            int n = _list.components.Count;
            UIComponent[] old = new UIComponent[n];
            for (int i = 0; i < n; i++) old[i] = _list.components[i];
            for (int i = 0; i < n; i++)
            {
                _list.RemoveUIComponent(old[i]);
                UnityEngine.Object.Destroy(old[i].gameObject);
            }
        }

        private float FillPillars(float y)
        {
            _kit.Button(_list, Text.Bridge, 12, 0, y, 90, 22, delegate { _pillarType = 0; Fill(); });
            _kit.Button(_list, Text.Middle, 12, 96, y, 90, 22, delegate { _pillarType = 1; Fill(); });
            y += 28;
            List<BuildingInfo> all = Keep.Order(Lists.Pillars(), "pillar", delegate(BuildingInfo b) { return b.name; }, Searching());
            string chosen = ChosenName(PartKind.Pillar, _pillarType);
            int shown = 0;
            for (int i = 0; i < all.Count && shown < Shown; i++)
            {
                string title = Lists.Title(all[i]);
                if (!Match(title)) continue;
                BuildingInfo building = all[i];
                UIButton b = Row(title, y, building, "pillar", delegate { Controller.Replace(PartKind.Pillar, _pillarType, building.name, 0); });
                UiKit.Choose(b, building.name == chosen);
                y += RowHigh + 2;
                shown++;
            }
            return y;
        }

        private float FillLights(float y)
        {
            List<PropInfo> all = Keep.Order(Lists.Lights(), "light", delegate(PropInfo p) { return p.name; }, Searching());
            string chosen = ChosenName(PartKind.Light, 0);
            int shown = 0;
            for (int i = 0; i < all.Count && shown < Shown; i++)
            {
                string title = Lists.Title(all[i]);
                if (!Match(title)) continue;
                PropInfo prop = all[i];
                UIButton b = Row(title, y, prop, "light", delegate { Controller.Replace(PartKind.Light, 0, prop.name, Distance(PartKind.Light, 0, Kinds.DefaultLightDistance(Controller.CurrentInfo()))); });
                UiKit.Choose(b, prop.name == chosen);
                y += RowHigh + 2;
                shown++;
            }
            return y;
        }

        private float FillTrees(float y)
        {
            _kit.Button(_list, Text.Left, 12, 0, y, 70, 22, delegate { _treeSide = 0; _treeAll = false; Fill(); });
            _kit.Button(_list, Text.MiddleLane, 12, 76, y, 70, 22, delegate { _treeSide = 1; _treeAll = false; Fill(); });
            _kit.Button(_list, Text.Right, 12, 152, y, 70, 22, delegate { _treeSide = 2; _treeAll = false; Fill(); });
            UIButton allSides = _kit.Button(_list, Text.AllLanes, 12, 228, y, 52, 22, delegate { _treeAll = !_treeAll; Fill(); });
            UiKit.Choose(allSides, _treeAll);
            y += 28;
            List<TreeInfo> all = Keep.Order(Lists.Trees(), "tree", delegate(TreeInfo t) { return t.name; }, Searching());
            string chosen = ChosenName(PartKind.Tree, _treeSide);
            int shown = 0;
            for (int i = 0; i < all.Count && shown < Shown; i++)
            {
                string title = Lists.Title(all[i]);
                if (!Match(title)) continue;
                TreeInfo tree = all[i];
                UIButton b = Row(title, y, tree, "tree", delegate { ChooseTree(tree.name); });
                UiKit.Choose(b, tree.name == chosen);
                y += RowHigh + 2;
                shown++;
            }
            return y;
        }

        private float FillWires(float y)
        {
            List<PropInfo> all = Keep.Order(Lists.Catenaries(), "wire", delegate(PropInfo p) { return p.name; }, Searching());
            string chosen = ChosenName(PartKind.Catenary, 0);
            int shown = 0;
            for (int i = 0; i < all.Count && shown < Shown; i++)
            {
                string title = Lists.Title(all[i]);
                if (!Match(title)) continue;
                PropInfo prop = all[i];
                UIButton b = Row(title, y, prop, "wire", delegate { Controller.Replace(PartKind.Catenary, 0, prop.name, 0); });
                UiKit.Choose(b, prop.name == chosen);
                y += RowHigh + 2;
                shown++;
            }
            return y;
        }

        private float FillGround(float y)
        {
            string[] names = { Text.None, Text.Pavement, Text.Gravel, Text.Dirt };
            for (int i = 0; i < names.Length; i++)
            {
                int n = i;
                _kit.Button(_list, names[i], 12, 0, y, 120, 22, delegate
                {
                    List<Part> parts = Controller.CurrentParts();
                    for (int p = parts.Count - 1; p >= 0; p--) if (parts[p].Kind == PartKind.Surface) parts.RemoveAt(p);
                    parts.Add(Part.SurfaceOf((byte)n));
                    Controller.Apply(parts);
                });
                y += 26;
            }
            return y;
        }

        private float FillColor(float y)
        {
            Color32[] colors = { new Color32(255, 255, 255, 255), new Color32(180, 180, 180, 255), new Color32(80, 80, 80, 255), new Color32(160, 40, 40, 255), new Color32(40, 80, 160, 255), new Color32(40, 120, 60, 255) };
            string[] names = { Text.White, Text.LightGrey, Text.DarkGrey, Text.Red, Text.Blue, Text.Green };
            Part now = Controller.CurrentParts().Find(delegate(Part p) { return p.Kind == PartKind.Color; });
            bool quick = false;
            if (now != null) _mixer.Set(new Color32(now.R, now.G, now.B, 255));
            for (int i = 0; i < colors.Length; i++)
            {
                Color32 c = colors[i];
                UIButton b = _kit.Button(_list, names[i], 12, 0, y, Width - 2 * Pad - 8, 32, delegate { ApplyColor(c); });
                b.textHorizontalAlignment = UIHorizontalAlignment.Left;
                _kit.Inset(b, 48, 4);
                // The button itself has no background until it is pointed at, so the color needs a shape of its own.
                _kit.Shape(b, UiKit.Box, UiKit.Faint, 4, 4, 36, 24);
                _kit.Shape(b, UiKit.Box, c, 5, 5, 34, 22);
                bool chosen = now != null && now.R == c.r && now.G == c.g && now.B == c.b;
                quick |= chosen;
                UiKit.Choose(b, chosen);
                y += 34;
            }
            return _mixer.Build(_list, y + 6, Width - 2 * Pad - 8, now != null && !quick, delegate { ApplyColor(_mixer.Color); });
        }

        private static void ApplyColor(Color32 c)
        {
            List<Part> parts = Controller.CurrentParts();
            for (int p = parts.Count - 1; p >= 0; p--) if (parts[p].Kind == PartKind.Color) parts.RemoveAt(p);
            parts.Add(Part.ColorOf(c.r, c.g, c.b, c.a));
            Controller.Apply(parts);
        }

        private float FillDecor(float y)
        {
            string[] names = { Text.HideMarks, Text.HideArrows, Text.HideSigns, Text.HideDecor, Text.HideStops, Text.HideLights, Text.HideCrossings };
            bool[] flags = CurrentDecor();
            for (int i = 0; i < names.Length; i++)
            {
                int at = i;
                UIButton b = _kit.Button(_list, names[i], 12, 0, y, Width - 2 * Pad - 8, 22, delegate
                {
                    bool[] next = CurrentDecor();
                    next[at] = !next[at];
                    List<Part> parts = Controller.CurrentParts();
                    for (int p = parts.Count - 1; p >= 0; p--) if (parts[p].Kind == PartKind.Decor) parts.RemoveAt(p);
                    parts.Add(Part.DecorOf(next));
                    Controller.Apply(parts);
                });
                UiKit.Choose(b, flags[i]);
                y += 24;
            }
            return y;
        }

        /// <summary>One choice, with the picture that comes with the asset, or one that is taken of it.</summary>
        private UIButton Row(string title, float y, PrefabInfo info, string kind, Action click)
        {
            const float high = RowHigh, picture = PictureSize - 4;
            string shown = title;
            _found = true;
            if (info != null && Keep.IsFavourite(kind, info.name)) shown = "* " + title;
            else if (info != null && Keep.IsHidden(kind, info.name)) shown = "- " + title;
            bool[] held = new bool[1];
            UIButton b = _kit.Button(_list, shown, 12, 0, y, Width - 2 * Pad - 8, high, delegate { if (!held[0]) click(); });
            b.textHorizontalAlignment = UIHorizontalAlignment.Left;
            _kit.Inset(b, PictureSize + 10, 4);
            string name = info != null ? info.name : "";
            b.eventMouseDown += delegate(UIComponent c, UIMouseEventParameter e)
            {
                if (e.buttons != UIMouseButton.Right) return;
                held[0] = true;
                if ((Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))) Keep.ToggleHidden(kind, name);
                else Keep.ToggleFavourite(kind, name);
                Fill();
                e.Use();
            };
            b.tooltip = Text.KeptHelp;
            if (info == null) return b;
            if (!Lists.HasPicture(info))
            {
                if (Pictures.Known(info)) ShowTaken(b, info);
                else _waiting.Add(new Waiting { Row = b, Info = info });
                return b;
            }
            Backdrop(b);
            UISprite sprite = UiKit.Add<UISprite>(b);
            sprite.atlas = info.m_Atlas;
            sprite.spriteName = info.m_Thumbnail;
            sprite.isInteractive = false;
            Rect part = info.m_Atlas[info.m_Thumbnail].region;
            Texture all = info.m_Atlas.texture;
            float wide = all == null ? picture : part.width * all.width, tall = all == null ? picture : part.height * all.height;
            float scale = Mathf.Min(picture / wide, picture / tall);
            _kit.Put(sprite, 4 + (picture - wide * scale) / 2f, (high - tall * scale) / 2f, wide * scale, tall * scale);
            return b;
        }

        private void ChooseNone()
        {
            if (_page == 0) Controller.Replace(PartKind.Pillar, _pillarType, null, 0);
            else if (_page == 1) Controller.Replace(PartKind.Light, 0, null, Kinds.DefaultLightDistance(Controller.CurrentInfo()));
            else if (_page == 2) ClearTrees();
            else if (_page == 3) Controller.Replace(PartKind.Catenary, 0, null, 0);
        }

        private void ChooseDefault()
        {
            if (_page == 0) Controller.Default(PartKind.Pillar, _pillarType);
            else if (_page == 1) Controller.Default(PartKind.Light, 0);
            else if (_page == 2) DefaultTrees();
            else if (_page == 3) Controller.Default(PartKind.Catenary, 0);
            else if (_page == 4) Controller.Default(PartKind.Surface, 0);
            else if (_page == 5) Controller.Default(PartKind.Color, 0);
            else Controller.Default(PartKind.Decor, 0);
        }

        private string ChosenName(byte kind, int number)
        {
            List<Part> parts = Controller.CurrentParts();
            for (int i = 0; i < parts.Count; i++)
                if (parts[i].Kind == kind && parts[i].Number == number) return parts[i].Name;
            return "";
        }

        private float Distance(byte kind, int number, float fallback)
        {
            List<Part> parts = Controller.CurrentParts();
            for (int i = 0; i < parts.Count; i++)
                if (parts[i].Kind == kind && parts[i].Number == number) return parts[i].Distance < DistanceMin ? fallback : parts[i].Distance;
            return fallback;
        }

        /// <summary>Lights and trees sit under a distance the player can set. Other pages keep the longer list.</summary>
        private void PlaceList()
        {
            bool on = CanSetDistance();
            ShowDistance(on);
            if (on)
            {
                ShowDistanceValue(CurrentDistance());
                _kit.Put(_list, Pad, 164, Width - 2 * Pad, 316);
                _listHigh = 316;
            }
            else
            {
                _kit.Put(_list, Pad, 120, Width - 2 * Pad, 360);
                _listHigh = 360;
            }
        }

        private bool CanSetDistance()
        {
            NetInfo info = Controller.CurrentInfo();
            if (info == null) return false;
            if (_page == 1)
            {
                string name = ChosenName(PartKind.Light, 0);
                if (name == null) return false;
                return name.Length > 0 || Kinds.DefaultLight(info) != null;
            }
            if (_page == 2)
            {
                string name = ChosenName(PartKind.Tree, _treeSide);
                if (name == null) return false;
                return name.Length > 0 || Kinds.DefaultTree(info, _treeSide) != null;
            }
            return false;
        }

        private float CurrentDistance()
        {
            if (_page == 2) return Distance(PartKind.Tree, _treeSide, Kinds.DefaultTreeDistance(Controller.CurrentInfo(), _treeSide));
            return Distance(PartKind.Light, 0, Kinds.DefaultLightDistance(Controller.CurrentInfo()));
        }

        private void ShowDistance(bool on)
        {
            _distanceName.isVisible = on;
            _distanceValue.isVisible = on;
            _less.isVisible = on;
            _more.isVisible = on;
            _track.isVisible = on;
            _distance.isVisible = on;
        }

        private void ShowDistanceValue(float distance)
        {
            float at = Mathf.Clamp(Mathf.Round(distance), DistanceMin, DistanceMax);
            _settingDistance = true;
            _distance.value = at;
            _distanceValue.text = Mathf.RoundToInt(at).ToString();
            _settingDistance = false;
        }

        private void NudgeDistance(int step)
        {
            ApplyDistance(_distance.value + step);
        }

        private void ApplyDistance(float distance)
        {
            if (!CanSetDistance()) return;
            float at = Mathf.Clamp(Mathf.Round(distance), DistanceMin, DistanceMax);
            ShowDistanceValue(at);
            if (_page == 2) Controller.SetDistance(PartKind.Tree, _treeSide, at);
            else Controller.SetDistance(PartKind.Light, 0, at);
        }

        private bool[] CurrentDecor()
        {
            bool[] flags = new bool[7];
            List<Part> parts = Controller.CurrentParts();
            for (int i = 0; i < parts.Count; i++)
                if (parts[i].Kind == PartKind.Decor && parts[i].Flags != null)
                    for (int f = 0; f < 7 && f < parts[i].Flags.Length; f++) flags[f] = parts[i].Flags[f];
            return flags;
        }

        private void ChooseTree(string name)
        {
            if (!_treeAll)
            {
                Controller.Replace(PartKind.Tree, _treeSide, name, Distance(PartKind.Tree, _treeSide, Kinds.DefaultTreeDistance(Controller.CurrentInfo(), _treeSide)));
                return;
            }
            for (int side = 0; side < 3; side++)
                Controller.Replace(PartKind.Tree, side, name, Distance(PartKind.Tree, side, Kinds.DefaultTreeDistance(Controller.CurrentInfo(), side)));
        }

        private void ClearTrees()
        {
            if (!_treeAll)
            {
                Controller.Replace(PartKind.Tree, _treeSide, null, Distance(PartKind.Tree, _treeSide, Kinds.DefaultTreeDistance(Controller.CurrentInfo(), _treeSide)));
                return;
            }
            for (int side = 0; side < 3; side++)
                Controller.Replace(PartKind.Tree, side, null, Distance(PartKind.Tree, side, Kinds.DefaultTreeDistance(Controller.CurrentInfo(), side)));
        }

        private void DefaultTrees()
        {
            if (!_treeAll) { Controller.Default(PartKind.Tree, _treeSide); return; }
            for (int side = 0; side < 3; side++) Controller.Default(PartKind.Tree, side);
        }

        private void Search()
        {
            Controller.Search = _search.text.Trim();
            _scroll = 0;
            Fill();
        }

        private bool Searching()
        {
            return Controller.Search != null && Controller.Search.Length > 0;
        }

        private bool Match(string title)
        {
            if (Controller.Search == null || Controller.Search.Length == 0) return true;
            return title.ToLower().Contains(Controller.Search.ToLower());
        }
    }
}
