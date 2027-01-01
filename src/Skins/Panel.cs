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
        public const float Width = 420, Height = 660, Pad = 16;
        private readonly UiKit _kit;
        private readonly UIPanel _root;
        private readonly UILabel _title, _help, _distanceName, _distanceValue;
        private readonly UITextField _search;
        private readonly UIPanel _list, _sheet;
        private readonly UIScrollbar _bar;
        private readonly Mixer _mixer;
        private readonly UIButton[] _tabs = new UIButton[7];
        private readonly UIButton _pipette, _paste, _less, _more;
        private readonly UISlider _distance;
        private readonly UISlicedSprite _track;
        private readonly string[] _pages = { Text.Pillars, Text.Lights, Text.Trees, Text.Wires, Text.Ground, Text.Color, Text.Decor };
        private int _page;
        private int _treeSide;
        private bool _treeAll;
        private int _pillarType;
        private PrefabInfo _chosen;
        private bool _filling, _settingDistance, _settingBar;
        private float _scroll, _content, _listHigh = Height - 200;
        private const float RowHigh = 60, PictureSize = 56;
        private const float RowStep = RowHigh + 2;
        private readonly List<Entry> _entries = new List<Entry>();
        /// <summary>Only the lines the player can see are there. A list can have thousands.</summary>
        private readonly List<Entry> _built = new List<Entry>();
        private float _entriesTop, _moved, _nextPicture;
        /// <summary>Pictures wait until the list has stood still for so many seconds.</summary>
        private const float Calm = 0.15f;
        private readonly Preview _preview;
        private const float DistanceMin = 2f, DistanceMax = 100f;

        /// <summary>A line in the list and the asset it stands for.</summary>
        private class Entry
        {
            public PrefabInfo Info;
            public string Kind;
            public bool Chosen, Waits;
            public Action Click;
            public UIButton Row;
        }

        /// <summary>How many lines the list has, also those out of sight.</summary>
        public int Listed { get { return _entries.Count; } }
        /// <summary>How many lines are there to be drawn.</summary>
        public int Drawn { get { return _built.Count; } }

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
            _list = _kit.Area(_root, Pad, 120, Width - 2 * Pad, Height - 200);
            _list.autoLayout = false;
            _list.clipChildren = true;
            _list.eventMouseWheel += Scroll;
            _root.eventMouseWheel += Scroll;
            _sheet = _kit.Area(_list, 0, 0, Width - 2 * Pad, Height - 200);
            _bar = MakeBar();
            _kit.Button(_root, Text.Copy, 12, Pad, Height - 66, 80, 24, delegate { if (Controller.Copy()) { Refresh(); _help.text = Text.CopyHelp; } });
            _paste = _kit.Button(_root, Text.Paste, 12, Pad + 88, Height - 66, 80, 24, delegate { Controller.StartPasting(!Controller.Pasting); Refresh(); });
            _pipette = _kit.Button(_root, Text.Pipette, 12, Pad + 176, Height - 66, 80, 24, delegate { Controller.StartPipette(); Refresh(); });
            _kit.Button(_root, Text.Reset, 12, Pad, Height - 38, 80, 24, delegate { Controller.ResetNetwork(); });
            _kit.Button(_root, Text.None, 12, Pad + 88, Height - 38, 80, 24, ChooseNone);
            _kit.Button(_root, Text.Default, 12, Pad + 176, Height - 38, 80, 24, ChooseDefault);
            _preview = new Preview(_kit, _root);
            UiKit.Stand(_root, new Vector2(80, 80));
        }

        public void Show(bool on)
        {
            if (!on && _search.hasFocus) _search.Unfocus();
            if (!on) Controller.Pipette = Controller.Pasting = false;
            _root.isVisible = on;
            if (on) Refresh();
        }

        public void Refresh()
        {
            NetInfo info = Controller.CurrentInfo();
            if (Controller.Pipette) _help.text = Text.PipetteHelp;
            else if (Controller.Pasting) _help.text = Text.PasteHelp;
            else if (info == null) _help.text = Text.PickSegment;
            else if (Controller.Chosen == 0) _help.text = Lists.Title(info) + ". " + Text.ApplyByRoad;
            else _help.text = Lists.Title(info);
            UiKit.Choose(_pipette, Controller.Pipette);
            UiKit.Choose(_paste, Controller.Pasting);
            _paste.disabledTextColor = UiKit.Faint;
            _paste.isEnabled = Controller.Copied != null;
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
                _chosen = null;
                // Only the lists of assets can be searched.
                _search.parent.isVisible = _page < 4;
                if (_page == 0) y = FillPillars(y);
                else if (_page == 1) y = FillLights(y);
                else if (_page == 2) y = FillTrees(y);
                else if (_page == 3) y = FillWires(y);
                else if (_page == 4) y = FillGround(y);
                else if (_page == 5) y = FillColor(y);
                else y = FillDecor(y);
                if (_page < 4 && Searching() && _entries.Count == 0) _kit.Label(_sheet, Text.NothingFound, 12, false, UiKit.Soft, 4, y + 6, Width - 2 * Pad - 8, 20, UIHorizontalAlignment.Left);
                _content = y;
                _kit.Put(_sheet, 0, 0, Width - 2 * Pad, Mathf.Max(_listHigh, _content));
                PlaceBar();
                MoveTo(_scroll);
            }
            finally { _filling = false; }
        }

        /// <summary>Takes one missing picture at a time, only of what the player can see, and never while the list moves.</summary>
        public void Tick()
        {
            if (!Visible) return;
            float now = Time.realtimeSinceStartup;
            if (now - _moved < Calm) return;
            PrefabInfo pointed = null;
            for (int i = 0; i < _built.Count; i++) if (_built[i].Row.containsMouse) pointed = _built[i].Info;
            if (_preview.Show(pointed ?? _chosen)) { Rest(now); return; }
            if (now < _nextPicture) return;
            for (int i = 0; i < _built.Count; i++)
            {
                Entry e = _built[i];
                if (!e.Waits) continue;
                e.Waits = false;
                if (!Pictures.Known(e.Info)) Pictures.Take(e.Info, Mathf.RoundToInt((PictureSize - 2) * _kit.Scale));
                ShowTaken(e.Row, e.Info);
                Rest(now);
                return;
            }
        }

        /// <summary>A model that is not in memory can take long to fetch. The game gets twice that time for itself before the next one.</summary>
        private void Rest(float began)
        {
            float now = Time.realtimeSinceStartup;
            _nextPicture = now + Mathf.Min(0.5f, 2f * (now - began));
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
            MoveTo(_scroll - e.wheelDelta * 48f);
            e.Use();
        }

        /// <summary>Moves the list. What is in it stays as it is, apart from the lines that come into sight or leave it.</summary>
        private void MoveTo(float scroll)
        {
            float to = Mathf.Clamp(scroll, 0, Mathf.Max(0, _content - _listHigh));
            if (to != _scroll) _moved = Time.realtimeSinceStartup;
            _scroll = to;
            _sheet.relativePosition = new Vector3(0, -Mathf.Round(_scroll * _kit.Scale));
            BuildRows();
            _settingBar = true;
            _bar.value = _scroll;
            _settingBar = false;
        }

        private void BuildRows()
        {
            int first = Mathf.Max(0, Mathf.FloorToInt((_scroll - _entriesTop) / RowStep)), last = Mathf.Min(_entries.Count - 1, Mathf.FloorToInt((_scroll + _listHigh - _entriesTop) / RowStep));
            for (int i = _built.Count - 1; i >= 0; i--)
            {
                int at = Mathf.RoundToInt((_built[i].Row.relativePosition.y / _kit.Scale - _entriesTop) / RowStep);
                if (at >= first && at <= last) continue;
                _sheet.RemoveUIComponent(_built[i].Row);
                UnityEngine.Object.Destroy(_built[i].Row.gameObject);
                _built[i].Row = null;
                _built.RemoveAt(i);
            }
            for (int i = first; i <= last; i++)
            {
                if (_entries[i].Row != null) continue;
                BuildRow(_entries[i], _entriesTop + i * RowStep);
                _built.Add(_entries[i]);
            }
        }

        private UIScrollbar MakeBar()
        {
            UIScrollbar bar = UiKit.Add<UIScrollbar>(_root);
            _kit.Put(bar, Width - 14, 120, 10, Height - 200);
            bar.orientation = UIOrientation.Vertical;
            UISlicedSprite track = _kit.Shape(bar, UiKit.Box, UiKit.Raise, 0, 0, 10, Height - 200), thumb = _kit.Shape(bar, UiKit.Box, UiKit.Faint, 0, 0, 10, 40);
            track.isInteractive = thumb.isInteractive = true;
            thumb.minimumSize = new Vector2(0, Mathf.Round(28 * _kit.Scale));
            bar.trackObject = track;
            bar.thumbObject = thumb;
            bar.minValue = 0;
            bar.stepSize = 1;
            bar.incrementAmount = 48;
            bar.scrollEasingTime = 0.1f;
            bar.eventValueChanged += delegate(UIComponent c, float value) { if (!_settingBar && !_filling) MoveTo(value); };
            return bar;
        }

        private void PlaceBar()
        {
            _settingBar = true;
            _bar.isVisible = _content > _listHigh;
            float top = Height - 80 - _listHigh;
            _kit.Put(_bar, Width - 14, top, 10, _listHigh);
            _kit.Put(_bar.trackObject, 0, 0, 10, _listHigh);
            _bar.maxValue = Mathf.Max(1, _content);
            _bar.scrollSize = _listHigh;
            _settingBar = false;
        }

        /// <summary>Unity takes a destroyed object off the list only at the end of the frame, so the children have to be taken off first.</summary>
        private void ClearList()
        {
            _entries.Clear();
            _built.Clear();
            int n = _sheet.components.Count;
            UIComponent[] old = new UIComponent[n];
            for (int i = 0; i < n; i++) old[i] = _sheet.components[i];
            for (int i = 0; i < n; i++)
            {
                _sheet.RemoveUIComponent(old[i]);
                UnityEngine.Object.Destroy(old[i].gameObject);
            }
        }

        /// <summary>The chosen asset, also when it is not among the lines that are shown.</summary>
        private static PrefabInfo Named<T>(List<T> all, string name) where T : PrefabInfo
        {
            if (string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < all.Count; i++) if (all[i].name == name) return all[i];
            return null;
        }

        private float FillPillars(float y)
        {
            UiKit.Choose(_kit.Button(_sheet, Text.Bridge, 12, 0, y, 90, 22, delegate { _pillarType = 0; Fill(); }), _pillarType == 0);
            UiKit.Choose(_kit.Button(_sheet, Text.Middle, 12, 96, y, 90, 22, delegate { _pillarType = 1; Fill(); }), _pillarType == 1);
            return List(Lists.Pillars(), "pillar", ChosenName(PartKind.Pillar, _pillarType), y + 28, delegate(string name) { Controller.Replace(PartKind.Pillar, _pillarType, name, 0); });
        }

        private float FillLights(float y)
        {
            return List(Lists.Lights(), "light", ChosenName(PartKind.Light, 0), y, delegate(string name) { Controller.Replace(PartKind.Light, 0, name, Distance(PartKind.Light, 0, Kinds.DefaultLightDistance(Controller.CurrentInfo()))); });
        }

        private float FillTrees(float y)
        {
            string[] sides = { Text.Left, Text.MiddleLane, Text.Right };
            for (int i = 0; i < 3; i++)
            {
                int side = i;
                UiKit.Choose(_kit.Button(_sheet, sides[i], 12, i * 76, y, 70, 22, delegate { _treeSide = side; _treeAll = false; Fill(); }), _treeAll || _treeSide == i);
            }
            UiKit.Choose(_kit.Button(_sheet, Text.AllLanes, 12, 228, y, 52, 22, delegate { _treeAll = !_treeAll; Fill(); }), _treeAll);
            return List(Lists.Trees(), "tree", ChosenName(PartKind.Tree, _treeSide), y + 28, ChooseTree);
        }

        private float FillWires(float y)
        {
            return List(Lists.Catenaries(), "wire", ChosenName(PartKind.Catenary, 0), y, delegate(string name) { Controller.Replace(PartKind.Catenary, 0, name, 0); });
        }

        /// <summary>Makes the list ready from y and down. The lines themselves are made when they come into sight.</summary>
        private float List<T>(List<T> assets, string kind, string chosen, float y, Action<string> choose) where T : PrefabInfo
        {
            List<T> all = Keep.Order(assets, kind, delegate(T a) { return a.name; }, Searching());
            _chosen = Named(all, chosen);
            _entriesTop = y;
            for (int i = 0; i < all.Count; i++)
            {
                if (Searching() && !Match(Lists.Title(all[i]))) continue;
                string name = all[i].name;
                _entries.Add(new Entry { Info = all[i], Kind = kind, Chosen = name == chosen, Click = delegate { choose(name); } });
            }
            return y + _entries.Count * RowStep;
        }

        private float FillGround(float y)
        {
            string[] names = { Text.None, Text.Pavement, Text.Gravel, Text.Dirt };
            for (int i = 0; i < names.Length; i++)
            {
                int n = i;
                _kit.Button(_sheet, names[i], 12, 0, y, 120, 22, delegate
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
                UIButton b = _kit.Button(_sheet, names[i], 12, 0, y, Width - 2 * Pad - 8, 32, delegate { ApplyColor(c); });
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
            return _mixer.Build(_sheet, y + 6, Width - 2 * Pad - 8, now != null && !quick, delegate { ApplyColor(_mixer.Color); });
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
                UIButton b = _kit.Button(_sheet, names[i], 12, 0, y, Width - 2 * Pad - 8, 22, delegate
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
        private void BuildRow(Entry entry, float y)
        {
            const float high = RowHigh, picture = PictureSize - 4;
            PrefabInfo info = entry.Info;
            string kind = entry.Kind, name = info.name, shown = Lists.Title(info);
            if (Keep.IsFavourite(kind, name)) shown = "* " + shown;
            else if (Keep.IsHidden(kind, name)) shown = "- " + shown;
            bool[] held = new bool[1];
            UIButton b = _kit.Button(_sheet, shown, 12, 0, y, Width - 2 * Pad - 8, high, delegate { if (!held[0]) entry.Click(); });
            entry.Row = b;
            UiKit.Choose(b, entry.Chosen);
            b.textHorizontalAlignment = UIHorizontalAlignment.Left;
            _kit.Inset(b, PictureSize + 10, 4);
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
            if (!Lists.HasPicture(info))
            {
                if (Pictures.Known(info)) ShowTaken(b, info);
                else entry.Waits = true;
                return;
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
                _kit.Put(_list, Pad, 164, Width - 2 * Pad, Height - 244);
                _listHigh = Height - 244;
            }
            else
            {
                _kit.Put(_list, Pad, 120, Width - 2 * Pad, Height - 200);
                _listHigh = Height - 200;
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
