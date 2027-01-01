using System;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>Hue, strength and brightness of a color of the player's own, with a slider for each.</summary>
    public class Mixer
    {
        private const int Steps = 128;
        private readonly UiKit _kit;
        private readonly Texture2D[] _strips = new Texture2D[3];
        private readonly float[] _parts = { 0.08f, 0.5f, 0.6f };
        private UISlicedSprite _swatch;
        private UILabel _code;

        public Mixer(UiKit kit)
        {
            _kit = kit;
            for (int i = 0; i < 3; i++)
            {
                _strips[i] = kit.Own(new Texture2D(Steps, 1, TextureFormat.ARGB32, false));
                _strips[i].wrapMode = TextureWrapMode.Clamp;
            }
        }

        public Color32 Color { get { return Mix(_parts[0], _parts[1], _parts[2]); } }

        public static Color32 Mix(float hue, float strength, float bright)
        {
            Color c = UnityEngine.Color.HSVToRGB(hue, strength, bright);
            c.a = 1f;
            return c;
        }

        /// <summary>Takes over a color, but keeps what the color cannot tell: grey has no hue, and black has no strength either.</summary>
        public void Set(Color32 c)
        {
            Color32 now = Color;
            if (now.r == c.r && now.g == c.g && now.b == c.b) return;
            float hue, strength, bright;
            UnityEngine.Color.RGBToHSV(c, out hue, out strength, out bright);
            if (bright > 0f && strength > 0f) _parts[0] = hue;
            if (bright > 0f) _parts[1] = strength;
            _parts[2] = bright;
        }

        /// <param name="apply">Called when the player lets go of a slider. To change the road at every step would be slow.</param>
        public float Build(UIComponent parent, float y, float wide, bool chosen, Action apply)
        {
            UIButton own = _kit.Button(parent, Text.OwnColor, 12, 0, y, wide, 32, apply);
            own.textHorizontalAlignment = UIHorizontalAlignment.Left;
            _kit.Inset(own, 48, 4);
            UiKit.Choose(own, chosen);
            _kit.Shape(own, UiKit.Box, UiKit.Faint, 4, 4, 36, 24);
            _swatch = _kit.Shape(own, UiKit.Box, Color, 5, 5, 34, 22);
            _code = _kit.Label(own, "", 12, false, UiKit.Soft, wide - 88, 6, 80, 20, UIHorizontalAlignment.Right);
            y += 38;
            string[] names = { Text.Hue, Text.Strength, Text.Brightness };
            for (int i = 0; i < 3; i++)
            {
                int at = i;
                const float left = 90;
                float room = wide - left - 12;
                _kit.Label(parent, names[i], 12, false, UiKit.Soft, 4, y, left - 8, 24, UIHorizontalAlignment.Left);
                UITextureSprite strip = UiKit.Add<UITextureSprite>(parent);
                strip.texture = _strips[i];
                strip.isInteractive = false;
                _kit.Put(strip, left, y + 7, room, 10);
                UISlider slider = UiKit.Add<UISlider>(parent);
                slider.atlas = _kit.Atlas;
                _kit.Put(slider, left, y, room, 24);
                slider.minValue = 0f;
                slider.maxValue = 1f;
                slider.stepSize = 0.005f;
                // The wheel scrolls the list.
                slider.scrollWheelAmount = 0f;
                slider.thumbObject = _kit.Shape(slider, UiKit.Dot, UiKit.Light, 0, 4, 16, 16);
                slider.value = _parts[i];
                slider.eventValueChanged += delegate(UIComponent c, float value) { _parts[at] = value; Show(); };
                slider.eventMouseUp += delegate { apply(); };
                y += 28;
            }
            Show();
            return y;
        }

        private void Show()
        {
            Color32 c = Color;
            UiKit.Paint(_swatch, c);
            _code.text = "#" + c.r.ToString("X2") + c.g.ToString("X2") + c.b.ToString("X2");
            for (int i = 0; i < 3; i++)
            {
                Color32[] row = new Color32[Steps];
                for (int x = 0; x < Steps; x++)
                {
                    float v = x / (Steps - 1f);
                    row[x] = i == 0 ? Mix(v, 1f, 1f) : i == 1 ? Mix(_parts[0], v, Mathf.Max(0.35f, _parts[2])) : Mix(_parts[0], _parts[1], v);
                }
                _strips[i].SetPixels32(row);
                _strips[i].Apply(false);
            }
        }
    }
}
