using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>A junction without its crossings and stop lines. They are painted in the picture of the road surface, so the surface has to
    /// stay and gets a picture of its own. Where they are in the picture was learned from Hide Crosswalks.</summary>
    public static class Marks
    {
        private static readonly string[] Maps = { "_MainTex", "_APRMap" };
        private static readonly Dictionary<Material, Material> Clean = new Dictionary<Material, Material>();
        private static readonly Dictionary<Texture, Texture2D> Pictures = new Dictionary<Texture, Texture2D>();
        private static readonly List<UnityEngine.Object> Made = new List<UnityEngine.Object>();

        /// <summary>The same material without markings. It is made once. When that fails the road keeps its own, markings and all.</summary>
        public static Material Without(Material own)
        {
            if (own == null) return own;
            Material clean;
            if (Clean.TryGetValue(own, out clean)) return clean != null ? clean : own;
            Clean[own] = own;
            try
            {
                Texture2D[] pictures = new Texture2D[Maps.Length];
                bool any = false;
                for (int i = 0; i < Maps.Length; i++)
                {
                    if (!own.HasProperty(Maps[i])) continue;
                    pictures[i] = Without(own.GetTexture(Maps[i]) as Texture2D);
                    any |= pictures[i] != null;
                }
                if (!any) return own;
                clean = new Material(own);
                Made.Add(clean);
                for (int i = 0; i < Maps.Length; i++) if (pictures[i] != null) clean.SetTexture(Maps[i], pictures[i]);
                Clean[own] = clean;
                return clean;
            }
            catch (Exception e)
            {
                Debug.Log("[CS1_Skins] The markings stay on " + own.name + ". " + e.Message);
                return own;
            }
        }

        public static void Forget()
        {
            for (int i = 0; i < Made.Count; i++) if (Made[i] != null) UnityEngine.Object.Destroy(Made[i]);
            Made.Clear();
            Clean.Clear();
            Pictures.Clear();
        }

        private static Texture2D Without(Texture2D own)
        {
            // Smaller ones are a single color, and have no markings.
            if (own == null || own.height < 32 || own.width < 32) return null;
            Texture2D clean;
            if (Pictures.TryGetValue(own, out clean)) return clean;
            bool solid = own.format == TextureFormat.DXT1 || own.format == TextureFormat.RGB24;
            RenderTexture before = RenderTexture.active, film = RenderTexture.GetTemporary(own.width, own.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            try
            {
                // The game keeps its pictures where only the graphics card can read them.
                Graphics.Blit(own, film);
                RenderTexture.active = film;
                clean = new Texture2D(own.width, own.height, solid ? TextureFormat.RGB24 : TextureFormat.ARGB32, true);
                Made.Add(clean);
                clean.ReadPixels(new Rect(0, 0, own.width, own.height), 0, 0, false);
            }
            finally
            {
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(film);
            }
            clean.name = own.name + " without markings";
            clean.wrapMode = own.wrapMode;
            clean.filterMode = own.filterMode;
            clean.anisoLevel = own.anisoLevel;
            clean.mipMapBias = own.mipMapBias;
            clean.SetPixels32(Cover(clean.GetPixels32(), own.width, own.height));
            clean.Apply(true);
            if (own.width % 4 == 0 && own.height % 4 == 0) clean.Compress(true);
            clean.Apply(false, true);
            Pictures[own] = clean;
            return clean;
        }

        /// <summary>The markings are in the first three tenths of the picture, nearest the road. The tenth after that is bare, and is drawn out over them.</summary>
        public static Color32[] Cover(Color32[] pixels, int wide, int high)
        {
            Color32[] covered = (Color32[])pixels.Clone();
            int until = high * 4 / 10, bare = high * 3 / 10;
            for (int y = 0; y < until; y++) Array.Copy(pixels, (bare + y * (until - bare) / until) * wide, covered, y * wide, wide);
            return covered;
        }
    }
}
