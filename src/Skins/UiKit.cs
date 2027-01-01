using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>
    /// Colors, shapes and small builders for the window. Places and sizes are given in units of 1/1080 of the screen height, like the
    /// game's own interface, but drawn in whole screen pixels. That keeps text and lines sharp on large screens.
    /// </summary>
    public class UiKit
    {
        // The same look as CS1_Visuals. The game keeps few steps of dark colors, so red, green and blue must be equal there or they drift
        // apart. The accent marks only what the player has chosen.
        public static readonly Color32 Ground = Grey(29), Raise = Grey(46), Chosen = Grey(64), Line = Grey(70), Faint = Grey(116), Soft = Grey(170);
        public static readonly Color32 Light = new Color32(237, 235, 231, 255);
        public static readonly Color32 Accent = new Color32(217, 183, 124, 255);

        public const string Box = "box", Thin = "thin", Sheet = "sheet", Shadow = "shadow", Dot = "dot", Bar = "bar";
        public const string Pill = "pill", Close = "close", Less = "less", More = "more", Check = "check", Ruler = "ruler", Logo = "logo";
        public const float IconSize = 24, ShadowSize = 26, PillWidth = 34, PillHeight = 18;
        /// <summary>The game places text this many screen pixels too high to look centered, on every screen.</summary>
        public const int TextDrop = 2;

        public readonly UITextureAtlas Atlas;
        /// <summary>Screen pixels for each unit.</summary>
        public readonly float Scale;
        private readonly float _screen;
        private static UIView _view;
        private readonly UIFont _regular, _bold;
        private readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>();
        private readonly List<Drawing> _drawings = new List<Drawing>();
        private readonly string _only;

        private static Color32 Grey(byte v) { return new Color32(v, v, v, 255); }

        /// <summary>How much of a pixel a shape covers, from 0 to 1. y grows downwards.</summary>
        private delegate float Cover(float x, float y);

        private class Drawing
        {
            public string Name;
            public int Wide, High, Border;
            public Cover Cover;
        }

        /// <param name="size">1 for the size of the game's own interface.</param>
        public UiKit(float size) : this(size, null) { }

        /// <param name="only">The name of the one picture that is needed, or null for all of them.</param>
        public UiKit(float size, string only)
        {
            _only = only;
            UIView view = UIView.GetAView();
            _screen = ScreenScale;
            Scale = _screen * size;
            _regular = Find("OpenSans-Regular", view.defaultFont);
            _bold = Find("OpenSans-Semibold", view.defaultFont);
            DrawShapes();
            Atlas = Pack(view.defaultAtlas.material);
        }

        /// <summary>True when the player has picked another resolution. Then everything has to be built again.</summary>
        public bool Outdated { get { return _screen != ScreenScale; } }

        /// <summary>Screen pixels for each unit of the game's own interface.</summary>
        public static float ScreenScale
        {
            get
            {
                // The game looks through a list for it, and this is asked for in every frame.
                if (_view == null) _view = UIView.GetAView();
                return Mathf.Clamp(_view.uiCamera.pixelHeight / (float)_view.fixedHeight, 0.5f, 4f);
            }
        }

        private static UIFont Find(string name, UIFont other)
        {
            foreach (UIFont f in Resources.FindObjectsOfTypeAll<UIFont>()) if (f.name == name && f.isValid) return f;
            return other;
        }

        public void Destroy()
        {
            foreach (UnityEngine.Object o in _owned) if (o != null) UnityEngine.Object.Destroy(o);
            _owned.Clear();
        }

        public T Own<T>(T o) where T : UnityEngine.Object { _owned.Add(o); return o; }

        // Shapes. All are white and get their color from the control.

        private void DrawShapes()
        {
            float round = 4f * Scale, thin = Mathf.Max(1f, Mathf.Round(Scale * 0.75f));
            int edge = Mathf.CeilToInt(round) + 1, all = 2 * edge + 2;
            Stretchy(Box, all, edge, delegate(float x, float y) { return Inside(Rounded(x, y, all, round)); });
            Stretchy(Thin, all, edge, delegate(float x, float y) { return Ring(Rounded(x, y, all, round), thin); });
            int sheet = Mathf.CeilToInt(7f * Scale) + 1, whole = 2 * sheet + 2;
            Stretchy(Sheet, whole, sheet, delegate(float x, float y) { return Inside(Rounded(x, y, whole, 7f * Scale)); });
            float soft = ShadowSize * Scale;
            int far = Mathf.CeilToInt(soft * 1.4f), wide = 2 * far + 2;
            Stretchy(Shadow, wide, far, delegate(float x, float y)
            {
                float near = Mathf.Clamp01(-Rounded(x, y, wide, soft * 1.2f) / soft);
                return near * near * (3f - 2f * near);
            });
            Add(Bar, 8, 8, 0, delegate { return 1f; });
            int dot = Mathf.CeilToInt(16f * Scale);
            Add(Dot, dot, dot, 0, delegate(float x, float y) { return Inside(Rounded(x, y, dot, dot / 2f)); });

            // Icons, in lines on a grid of 24 by 24.
            Icon(Close, 7.5f, 7.5f, 16.5f, 16.5f, 16.5f, 7.5f, 7.5f, 16.5f);
            Icon(Less, 7.5f, 12, 16.5f, 12);
            Icon(More, 7.5f, 12, 16.5f, 12, 12, 7.5f, 12, 16.5f);
            Icon(Check, 7f, 12.5f, 10.5f, 16f, 10.5f, 16f, 17.5f, 8.5f);
            Icon(Ruler, 3.5f, 15.5f, 15.5f, 3.5f, 15.5f, 3.5f, 20.5f, 8.5f, 20.5f, 8.5f, 8.5f, 20.5f, 8.5f, 20.5f, 3.5f, 15.5f,
                6.5f, 12.5f, 8.25f, 14.25f, 9.5f, 9.5f, 12f, 12f, 12.5f, 6.5f, 14.25f, 8.25f);
            Icon(Logo, 12, 4, 12, 15, 8, 20, 16, 20, 8, 8, 16, 8, 9, 8, 9, 12, 15, 8, 15, 12);
            int length = Mathf.RoundToInt(PillWidth * Scale), high = Mathf.RoundToInt(PillHeight * Scale);
            Add(Pill, length, high, 0, delegate(float x, float y)
            {
                float r = high / 2f, dx = Mathf.Max(0f, Mathf.Abs(x - length / 2f) - length / 2f + r);
                return Inside(Mathf.Sqrt(dx * dx + (y - r) * (y - r)) - r);
            });
        }

        private void Stretchy(string name, int size, int border, Cover cover) { Add(name, size, size, border, cover); }

        private void Add(string name, int wide, int high, int border, Cover cover)
        {
            if (_only != null && name != _only) return;
            _drawings.Add(new Drawing { Name = name, Wide = wide, High = high, Border = border, Cover = cover });
        }

        /// <param name="lines">Start x, start y, end x and end y of each line.</param>
        private void Icon(string name, params float[] lines)
        {
            int size = Mathf.RoundToInt(IconSize * Scale);
            Add(name, size, size, 0, delegate(float px, float py)
            {
                float x = px * IconSize / size, y = py * IconSize / size, near = 99f;
                for (int i = 0; i < lines.Length; i += 4) near = Mathf.Min(near, ToLine(x, y, lines[i], lines[i + 1], lines[i + 2], lines[i + 3]));
                return Mathf.Clamp01((0.75f - near) * Scale + 0.5f);
            });
        }

        /// <summary>Distance to the edge of a square with round corners. Below 0 is inside.</summary>
        private static float Rounded(float x, float y, float size, float radius)
        {
            float dx = Mathf.Abs(x - size / 2f) - size / 2f + radius, dy = Mathf.Abs(y - size / 2f) - size / 2f + radius;
            float ax = Mathf.Max(dx, 0f), ay = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(ax * ax + ay * ay) + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
        }

        private static float Inside(float distance) { return Mathf.Clamp01(0.5f - distance); }

        private static float Ring(float distance, float width) { return Inside(distance) - Inside(distance + width); }

        private static float ToLine(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy));
            dx = x - ax - t * dx; dy = y - ay - t * dy;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>Puts all drawings side by side in one texture.</summary>
        private UITextureAtlas Pack(Material like)
        {
            const int gap = 2;
            int wide = gap, high = 0;
            foreach (Drawing d in _drawings) { wide += d.Wide + gap; high = Mathf.Max(high, d.High); }
            Color32[] pixels = new Color32[wide * high];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 0);
            Texture2D t = Own(new Texture2D(wide, high, TextureFormat.ARGB32, false));
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            UITextureAtlas atlas = Own(ScriptableObject.CreateInstance<UITextureAtlas>());
            atlas.name = "CS1_Skins";
            Material m = Own(new Material(like));
            m.mainTexture = t;
            atlas.material = m;
            int left = gap;
            foreach (Drawing d in _drawings)
            {
                for (int y = 0; y < d.High; y++)
                    for (int x = 0; x < d.Wide; x++)
                        pixels[(d.High - 1 - y) * wide + left + x] = new Color32(255, 255, 255, (byte)(d.Cover(x + 0.5f, y + 0.5f) * 255f + 0.5f));
                // The plain bar is stretched a lot, so its edges must not touch the empty pixels next to it.
                float inset = d.Name == Bar ? 2f : 0f;
                Rect place = new Rect((left + inset) / wide, inset / high, (d.Wide - 2f * inset) / wide, (d.High - 2f * inset) / high);
                atlas.AddSprite(new UITextureAtlas.SpriteInfo { name = d.Name, texture = t, region = place, border = new RectOffset(d.Border, d.Border, d.Border, d.Border) });
                left += d.Wide + gap;
            }
            t.SetPixels32(pixels);
            t.Apply(false);
            _drawings.Clear();
            return atlas;
        }

        // Builders

        /// <summary>A part of the interface with nothing around it. Everything inside is drawn in screen pixels.</summary>
        public T Root<T>(string name, float w, float h) where T : UIComponent
        {
            T c = UIView.GetAView().AddUIComponent(typeof(T)) as T;
            c.name = name;
            c.transform.localScale = new Vector3(1f / _screen, 1f / _screen, 1f);
            c.size = new Vector2(Mathf.Round(w * Scale), Mathf.Round(h * Scale));
            return c;
        }

        public static T Add<T>(UIComponent parent) where T : UIComponent
        {
            T c = parent.AddUIComponent<T>();
            // Unity lets a new part keep its size on the screen, so it has to be told to follow the scale of the root.
            c.transform.localScale = Vector3.one;
            return c;
        }

        /// <summary>Moves something with nothing around it, but never out of the screen.</summary>
        public void Move(UIComponent root, Vector2 at, Vector2 screen)
        {
            float x = Mathf.Clamp(at.x, 0, Mathf.Max(0, screen.x - root.width / _screen)), y = Mathf.Clamp(at.y, 0, Mathf.Max(0, screen.y - root.height / _screen));
            root.relativePosition = new Vector3(x, y);
            Settle(root);
        }

        /// <summary>Puts something with nothing around it in its place, on whole pixels.</summary>
        public static void Stand(UIComponent root, Vector2 at)
        {
            root.relativePosition = at;
            Settle(root);
        }

        /// <summary>
        /// Moves something with nothing around it to the nearest whole pixel, or every line in it would be blurred. When the game runs in a
        /// window, its interface is often a little wider than the screen, and then the edge that places are counted from is between two pixels.
        /// So this is measured on the screen. It is done again in every frame, because the game puts everything back on its own units when the
        /// screen gets another size.
        /// </summary>
        public static void Settle(UIComponent root)
        {
            if (_view == null) _view = UIView.GetAView();
            Camera camera = _view.uiCamera;
            Vector3 now = camera.WorldToScreenPoint(root.GetCorners()[0]), to = new Vector3(Mathf.Round(now.x), Mathf.Round(now.y), now.z);
            if (Mathf.Abs(to.x - now.x) + Mathf.Abs(to.y - now.y) < 0.02f) return;
            root.transform.position += camera.ScreenToWorldPoint(to) - camera.ScreenToWorldPoint(now);
        }

        /// <summary>Places a part inside another. Both edges are rounded, so neighbours never leave a gap.</summary>
        public void Put(UIComponent c, float x, float y, float w, float h)
        {
            float left = Mathf.Round(x * Scale), top = Mathf.Round(y * Scale);
            c.size = new Vector2(Mathf.Round((x + w) * Scale) - left, Mathf.Round((y + h) * Scale) - top);
            c.relativePosition = new Vector3(left, top);
        }

        public UIPanel Area(UIComponent parent, float x, float y, float w, float h)
        {
            UIPanel p = Add<UIPanel>(parent);
            Put(p, x, y, w, h);
            return p;
        }

        public UISlicedSprite Shape(UIComponent parent, string sprite, Color32 color, float x, float y, float w, float h)
        {
            UISlicedSprite s = Add<UISlicedSprite>(parent);
            s.atlas = Atlas;
            // Before the size, because a sprite with borders cannot be smaller than them.
            s.spriteName = sprite;
            Paint(s, color);
            s.isInteractive = false;
            Put(s, x, y, w, h);
            return s;
        }

        /// <summary>What is turned off keeps its colors and is only dimmed. The game would draw it white.</summary>
        public static void Paint(UIComponent c, Color32 color) { c.color = c.disabledColor = color; }

        /// <summary>A line one screen pixel wide, or two on the largest screens.</summary>
        public UISlicedSprite Rule(UIComponent parent, float x, float y, float w)
        {
            UISlicedSprite s = Shape(parent, Bar, Line, x, y, w, 1f);
            s.height = Mathf.Max(1f, Mathf.Round(Scale * 0.6f));
            return s;
        }

        /// <param name="size">Height of the letters' line in units, 16 for the game's normal text.</param>
        public UILabel Label(UIComponent parent, string text, float size, bool bold, Color32 color, float x, float y, float w, float h, UIHorizontalAlignment align)
        {
            UILabel l = Add<UILabel>(parent);
            l.autoSize = false;
            l.font = bold ? _bold : _regular;
            l.textScale = Letters(size);
            // More than one line fits only in a tall label.
            bool lines = h > 2f * size;
            l.wordWrap = lines;
            l.textColor = color;
            l.textAlignment = align;
            l.verticalAlignment = lines ? UIVerticalAlignment.Top : UIVerticalAlignment.Middle;
            l.text = text;
            l.isInteractive = false;
            Put(l, x, y, w, h);
            l.relativePosition += new Vector3(0, TextDrop);
            return l;
        }

        /// <summary>How the game is told the size of a text. It rounds the letters up to whole pixels, and in a small window that is so much that a line would not have room.</summary>
        private float Letters(float size) { return (Scale < 1f ? Mathf.Round(size * Scale) : size * Scale) / 16f; }

        /// <summary>How wide a line of text is, in units.</summary>
        public float Measure(string text, float size, bool bold)
        {
            using (UIFontRenderer r = (bold ? _bold : _regular).ObtainRenderer())
            {
                r.maxSize = new Vector2(4096, 4096);
                r.pixelRatio = 1f;
                r.textScale = Letters(size);
                return r.MeasureString(text).x / Scale;
            }
        }

        /// <summary>A button with text and no background until it is pointed at.</summary>
        public UIButton Button(UIComponent parent, string text, float size, float x, float y, float w, float h, Action click)
        {
            UIButton b = Add<UIButton>(parent);
            Style(b, text, size);
            Put(b, x, y, w, h);
            OnClick(b, click);
            Choose(b, false);
            return b;
        }

        /// <summary>A field to write in, with a frame that shows where it is.</summary>
        /// <param name="hint">Shown while the field is empty.</param>
        public UITextField Field(UIComponent parent, string hint, float size, float x, float y, float w, float h)
        {
            UIPanel room = Area(parent, x, y, w, h);
            UISlicedSprite frame = Shape(room, Thin, Line, 0, 0, w, h);
            UITextField f = Add<UITextField>(room);
            f.atlas = Atlas;
            f.font = _regular;
            f.textScale = Letters(size);
            f.textColor = Light;
            f.disabledTextColor = Faint;
            f.normalBgSprite = f.hoveredBgSprite = f.focusedBgSprite = f.disabledBgSprite = "";
            f.horizontalAlignment = UIHorizontalAlignment.Left;
            f.builtinKeyNavigation = true;
            f.isInteractive = true;
            f.readOnly = false;
            // Otherwise the game puts the old text back when the player clicks somewhere else.
            f.submitOnFocusLost = true;
            f.selectOnFocus = true;
            f.selectionSprite = Bar;
            f.selectionBackgroundColor = new Color32(217, 183, 124, 90);
            f.cursorWidth = Mathf.Max(1, Mathf.RoundToInt(Scale));
            f.cursorBlinkTime = 0.45f;
            f.maxLength = 60;
            Put(f, 0, 0, w - IconSize - 2, h);
            // The game writes from the top of the field, and has no way to center the text.
            int above = Mathf.RoundToInt((h - size * 1.36f) / 2f * Scale);
            f.padding = new RectOffset(Mathf.RoundToInt(8f * Scale), Mathf.RoundToInt(6f * Scale), above + 2 * TextDrop, Mathf.Max(0, above - 2 * TextDrop));
            UILabel empty = Label(room, hint, size, false, Faint, 8, h / 2 - size, w - 14, 2 * size, UIHorizontalAlignment.Left);
            UIButton clear = IconButton(room, Close, w - IconSize - 1, (h - IconSize) / 2f, delegate { f.text = ""; });
            clear.isVisible = false;
            f.eventEnterFocus += delegate { frame.color = Accent; empty.isVisible = false; };
            f.eventLeaveFocus += delegate { frame.color = Line; empty.isVisible = f.text.Length == 0; };
            f.eventTextChanged += delegate { empty.isVisible = f.text.Length == 0 && !f.hasFocus; clear.isVisible = f.text.Length > 0; };
            // Escape puts the old text back too, and the game does not say that the text has changed.
            f.eventTextCancelled += delegate { clear.isVisible = f.text.Length > 0; };
            return f;
        }

        public void Style(UIButton b, string text, float size)
        {
            b.atlas = Atlas;
            b.font = _regular;
            b.text = text;
            b.textScale = Letters(size);
            b.textHorizontalAlignment = UIHorizontalAlignment.Center;
            b.textVerticalAlignment = UIVerticalAlignment.Middle;
            Inset(b, 0, 0);
        }

        /// <summary>Keeps the text of a button away from its sides.</summary>
        public void Inset(UIButton b, float left, float right)
        {
            // Half of the space above moves centered text down.
            b.textPadding = new RectOffset(Mathf.RoundToInt(left * Scale), Mathf.RoundToInt(right * Scale), 2 * TextDrop, 0);
        }

        public UIButton IconButton(UIComponent parent, string icon, float x, float y, Action click)
        {
            UIButton b = Button(parent, "", 12, x, y, IconSize, IconSize, click);
            ShowIcon(b, icon);
            Tint(b, Soft);
            return b;
        }

        public static void ShowIcon(UIButton b, string icon)
        {
            b.normalBgSprite = b.hoveredBgSprite = b.pressedBgSprite = b.focusedBgSprite = b.disabledBgSprite = "";
            b.normalFgSprite = b.hoveredFgSprite = b.pressedFgSprite = b.focusedFgSprite = b.disabledFgSprite = icon;
            b.foregroundSpriteMode = UIForegroundSpriteMode.Stretch;
        }

        public static void Tint(UIButton b, Color32 rest)
        {
            b.color = b.focusedColor = b.disabledColor = rest;
            b.hoveredColor = b.pressedColor = Light;
        }

        public static void OnClick(UIComponent c, Action click)
        {
            if (click == null) return;
            MouseEventHandler handler = delegate(UIComponent x, UIMouseEventParameter e) { e.Use(); click(); };
            c.eventClick += handler;
            // The game reports a quick second click only as a double click.
            c.eventDoubleClick += handler;
        }

        /// <summary>One of several choices. Quiet until it is chosen or pointed at.</summary>
        public static void Choose(UIButton b, bool chosen)
        {
            b.normalBgSprite = b.focusedBgSprite = chosen ? Box : "";
            b.hoveredBgSprite = b.pressedBgSprite = Box;
            b.disabledBgSprite = "";
            b.color = b.focusedColor = b.disabledColor = Chosen;
            b.hoveredColor = b.pressedColor = chosen ? Chosen : Raise;
            Ink(b, chosen ? Light : Soft);
            b.disabledTextColor = b.textColor;
        }

        public static void Ink(UIButton b, Color32 rest)
        {
            b.textColor = b.focusedTextColor = rest;
            b.hoveredTextColor = b.pressedTextColor = Light;
            b.disabledTextColor = Faint;
        }
    }
}
