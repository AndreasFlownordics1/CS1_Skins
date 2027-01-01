using System;
using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>
    /// Small pictures of assets that come without one. Each is taken once, in the same daylight whatever the time in the city is, and on the
    /// same backdrop as the pictures that come with the assets.
    /// </summary>
    public static class Pictures
    {
        /// <summary>A clear blue-grey. Dark steel, pale concrete and green leaves all stand out from it.</summary>
        public static readonly Color32 Backdrop = new Color32(108, 138, 170, 255);
        /// <summary>A thing darker than this on average is made brighter, but never more than so many times.</summary>
        private const float Bright = 115f, MostGain = 3.5f;
        /// <summary>Taken larger and made smaller, so that thin poles get smooth edges.</summary>
        private const int Finer = 3;
        private const float View = 30f;

        private struct Piece
        {
            public Mesh Mesh;
            public Material Material;
            public Matrix4x4 Place;
            public Color Color;
        }

        private static readonly Dictionary<PrefabInfo, Texture2D> Taken = new Dictionary<PrefabInfo, Texture2D>();
        /// <summary>The large pictures beside the window. Only the last ones are kept, because each takes up to a megabyte.</summary>
        private static readonly Dictionary<PrefabInfo, Texture2D> Large = new Dictionary<PrefabInfo, Texture2D>();
        private static readonly Queue<PrefabInfo> Order = new Queue<PrefabInfo>();
        private const int MostLarge = 24;
        private static Camera _camera;

        public static bool Known(PrefabInfo info) { return Taken.ContainsKey(info); }

        /// <summary>The picture, or null when it has not been taken or nothing could be seen on it.</summary>
        public static Texture2D Of(PrefabInfo info)
        {
            Texture2D t;
            return Taken.TryGetValue(info, out t) ? t : null;
        }

        public static void Forget()
        {
            foreach (Texture2D t in Taken.Values) if (t != null) UnityEngine.Object.Destroy(t);
            Taken.Clear();
            foreach (Texture2D t in Large.Values) if (t != null) UnityEngine.Object.Destroy(t);
            Large.Clear();
            Order.Clear();
            if (_camera != null) UnityEngine.Object.Destroy(_camera.gameObject);
            _camera = null;
        }

        /// <summary>Takes one picture. Only once in a frame, because Unity keeps what is drawn for a camera until the frame ends.</summary>
        public static void Take(PrefabInfo info, int size)
        {
            Texture2D picture = null;
            try { picture = Draw(info, Mathf.Clamp(size, 16, 256), Finer); }
            catch (Exception e) { Mod.Fail("No picture could be taken of " + info.name + ".", e); }
            Taken[info] = picture;
        }

        public static bool LargeKnown(PrefabInfo info) { return Large.ContainsKey(info); }

        /// <summary>The large picture, or null when it has not been taken or nothing could be seen on it.</summary>
        public static Texture2D LargeOf(PrefabInfo info)
        {
            Texture2D t;
            return Large.TryGetValue(info, out t) ? t : null;
        }

        /// <summary>Takes a large picture, also of an asset that comes with a small one. Counts as the one picture of the frame.</summary>
        public static void TakeLarge(PrefabInfo info, int size)
        {
            if (Large.ContainsKey(info)) return;
            Texture2D picture = null;
            try { picture = Draw(info, Mathf.Clamp(size, 16, 512), 2); }
            catch (Exception e) { Mod.Fail("No large picture could be taken of " + info.name + ".", e); }
            while (Order.Count >= MostLarge)
            {
                PrefabInfo oldest = Order.Dequeue();
                if (Large[oldest] != null) UnityEngine.Object.Destroy(Large[oldest]);
                Large.Remove(oldest);
            }
            Large[info] = picture;
            Order.Enqueue(info);
        }

        private static List<Piece> Pieces(PrefabInfo info)
        {
            List<Piece> all = new List<Piece>();
            BuildingInfo building = info as BuildingInfo;
            PropInfo prop = info as PropInfo;
            TreeInfo tree = info as TreeInfo;
            if (building != null)
            {
                Add(all, building.m_mesh, building.m_material, Matrix4x4.identity, building.m_color0);
                if (building.m_subMeshes != null)
                    foreach (BuildingInfo.MeshInfo sub in building.m_subMeshes)
                        if (sub != null && sub.m_subInfo != null)
                            Add(all, sub.m_subInfo.m_mesh, sub.m_subInfo.m_material, Matrix4x4.TRS(sub.m_position, Quaternion.AngleAxis(sub.m_angle, Vector3.down), Vector3.one), building.m_color0);
            }
            else if (prop != null) Add(all, prop.m_mesh, prop.m_material, Matrix4x4.identity, prop.m_color0);
            else if (tree != null) Add(all, tree.m_mesh, tree.m_material, Matrix4x4.identity, tree.m_defaultColor);
            return all;
        }

        private static void Add(List<Piece> all, Mesh mesh, Material material, Matrix4x4 place, Color color)
        {
            if (mesh != null && material != null) all.Add(new Piece { Mesh = mesh, Material = material, Place = place, Color = color });
        }

        private static Texture2D Draw(PrefabInfo info, int size, int finer)
        {
            List<Piece> pieces = Pieces(info);
            if (pieces.Count == 0) return null;
            Quaternion turn = Quaternion.Euler(-20f, 0f, 0f) * Quaternion.Euler(0f, 145f, 0f);
            Matrix4x4 turned = Matrix4x4.TRS(Vector3.zero, turn, Vector3.one);
            Vector3 low = Vector3.one * float.MaxValue, high = Vector3.one * float.MinValue;
            foreach (Piece p in pieces)
            {
                Bounds b = p.Mesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    corner = (turned * p.Place).MultiplyPoint3x4(corner);
                    low = Vector3.Min(low, corner);
                    high = Vector3.Max(high, corner);
                }
            }
            Vector3 middle = (low + high) / 2f, half = (high - low) / 2f;
            float show = Mathf.Max(half.x, half.y);
            if (info is BuildingInfo && half.y > 2f * half.x)
            {
                // Most of a tall pillar is the same all the way down. What tells them apart is at the top.
                show = 2f * half.x;
                middle.y = high.y - show;
            }
            if (show < 0.01f) return null;
            show *= 1.06f;
            float away = show / Mathf.Tan(View * 0.5f * Mathf.Deg2Rad) + half.z;

            int layer = LayerMask.NameToLayer("Offscreen");
            if (layer < 0) return null;
            if (_camera == null) _camera = MakeCamera(layer);
            _camera.transform.position = new Vector3(0f, 0f, -away);
            _camera.transform.rotation = Quaternion.identity;
            _camera.nearClipPlane = Mathf.Max(0.01f, (away - half.z) * 0.5f);
            _camera.farClipPlane = (away + half.z) * 1.5f + 10f;
            Matrix4x4 centred = Matrix4x4.TRS(-middle, turn, Vector3.one);
            BuildingManager names = Singleton<BuildingManager>.instance;
            foreach (Piece p in pieces)
            {
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                block.SetColor(names.ID_Color, p.Color);
                block.SetVector(names.ID_ObjectIndex, RenderManager.DefaultColorLocation);
                if (info is BuildingInfo) block.SetVector(names.ID_BuildingState, new Vector4(0f, 1000f, 0f, 0f));
                Graphics.DrawMesh(p.Mesh, centred * p.Place, p.Material, layer, _camera, 0, block, false, false);
            }

            int large = size * finer;
            RenderTexture before = RenderTexture.active, film = RenderTexture.GetTemporary(large, large, 24, RenderTextureFormat.ARGB32);
            Texture2D raw = null;
            try
            {
                _camera.targetTexture = film;
                InDaylight(layer);
                RenderTexture.active = film;
                raw = new Texture2D(large, large, TextureFormat.ARGB32, false);
                raw.ReadPixels(new Rect(0, 0, large, large), 0, 0);
                Color32[] pixels = Develop(raw.GetPixels32(), size, finer);
                if (pixels == null) return null;
                Texture2D t = new Texture2D(size, size, TextureFormat.ARGB32, false);
                t.name = "CS1_Skins picture";
                t.wrapMode = TextureWrapMode.Clamp;
                t.SetPixels32(pixels);
                // Only the graphics card needs it from here on.
                t.Apply(false, true);
                return t;
            }
            finally
            {
                _camera.targetTexture = null;
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(film);
                if (raw != null) UnityEngine.Object.Destroy(raw);
            }
        }

        private static Camera MakeCamera(int layer)
        {
            GameObject o = new GameObject("CS1_Skins_Pictures");
            UnityEngine.Object.DontDestroyOnLoad(o);
            Camera c = o.AddComponent<Camera>();
            c.enabled = false;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = Backdrop;
            c.cullingMask = 1 << layer;
            c.fieldOfView = View;
            c.aspect = 1f;
            return c;
        }

        /// <summary>Lets the sun of the city light the picture, and puts everything back before the city itself is drawn.</summary>
        private static void InDaylight(int layer)
        {
            DayNightProperties day = DayNightProperties.instance;
            Light sun = day != null ? day.sunLightSource : null, moon = day != null ? day.moonLightSource : null;
            bool view = Singleton<InfoManager>.instance.CurrentMode != InfoManager.InfoMode.None, moonOn = moon != null && moon.enabled, sunOn = false;
            Quaternion turned = Quaternion.identity;
            float strong = 0f;
            Color color = Color.white;
            LightShadows shadows = LightShadows.None;
            int lights = 0;
            if (sun != null)
            {
                sunOn = sun.enabled; turned = sun.transform.rotation; strong = sun.intensity; color = sun.color; shadows = sun.shadows; lights = sun.cullingMask;
            }
            try
            {
                if (view) { Shader.DisableKeyword("INFOMODE_ON"); Shader.EnableKeyword("INFOMODE_OFF"); }
                if (moon != null) moon.enabled = false;
                if (sun != null)
                {
                    sun.transform.rotation = Quaternion.Euler(40f, 30f, 0f);
                    sun.intensity = 2f;
                    sun.color = Color.white;
                    sun.shadows = LightShadows.None;
                    sun.cullingMask = lights | 1 << layer;
                    sun.enabled = true;
                }
                _camera.Render();
            }
            finally
            {
                if (view) { Shader.DisableKeyword("INFOMODE_OFF"); Shader.EnableKeyword("INFOMODE_ON"); }
                if (moon != null) moon.enabled = moonOn;
                if (sun != null)
                {
                    sun.transform.rotation = turned; sun.intensity = strong; sun.color = color; sun.shadows = shadows; sun.cullingMask = lights; sun.enabled = sunOn;
                }
            }
        }

        /// <summary>Makes a dark thing brighter without touching the backdrop, and then the whole picture smaller. Null when there is nothing on it.</summary>
        public static Color32[] Develop(Color32[] raw, int size, int finer)
        {
            int seen = 0;
            float light = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                if (IsBackdrop(raw[i])) continue;
                seen++;
                light += 0.3f * raw[i].r + 0.59f * raw[i].g + 0.11f * raw[i].b;
            }
            if (seen * 500 < raw.Length) return null;
            float gain = Mathf.Clamp(Bright / Mathf.Max(1f, light / seen), 1f, MostGain);
            Color32[] small = new Color32[size * size];
            int each = finer * finer, large = size * finer;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = 0f, g = 0f, b = 0f;
                    for (int dy = 0; dy < finer; dy++)
                        for (int dx = 0; dx < finer; dx++)
                        {
                            Color32 c = raw[(y * finer + dy) * large + x * finer + dx];
                            float times = IsBackdrop(c) ? 1f : gain;
                            r += Mathf.Min(255f, c.r * times);
                            g += Mathf.Min(255f, c.g * times);
                            b += Mathf.Min(255f, c.b * times);
                        }
                    small[y * size + x] = new Color32((byte)(r / each + 0.5f), (byte)(g / each + 0.5f), (byte)(b / each + 0.5f), 255);
                }
            return small;
        }

        private static bool IsBackdrop(Color32 c)
        {
            return Math.Abs(c.r - Backdrop.r) <= 3 && Math.Abs(c.g - Backdrop.g) <= 3 && Math.Abs(c.b - Backdrop.b) <= 3;
        }
    }
}
