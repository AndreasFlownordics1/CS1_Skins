using ColossalFramework.UI;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>A large picture beside the window of what the mouse points at in the list, or else of what is chosen.</summary>
    public class Preview
    {
        public const float Width = 264, Height = 316, Gap = 10;
        private const float Inner = 240, Edge = 12;
        /// <summary>The mouse has to rest this many seconds, so that moving down the list does not take a picture of every line.</summary>
        private const float Rest = 0.2f;
        private readonly UiKit _kit;
        private readonly UIPanel _root, _card;
        private readonly UITextureSprite _model;
        private readonly UISprite _thumbnail;
        private readonly UILabel _name;
        private PrefabInfo _next, _shown;
        private float _since;
        private bool _left;

        public Preview(UiKit kit, UIPanel root)
        {
            _kit = kit;
            _root = root;
            _card = kit.Area(root, Panel.Width + Gap, 0, Width, Height);
            _card.name = "Preview";
            // Clicks go through to the city.
            _card.isInteractive = false;
            kit.Shape(_card, UiKit.Sheet, UiKit.Ground, 0, 0, Width, Height);
            kit.Shape(_card, UiKit.Box, Pictures.Backdrop, Edge, Edge, Inner, Inner);
            _model = UiKit.Add<UITextureSprite>(_card);
            _model.isInteractive = false;
            kit.Put(_model, Edge + 2, Edge + 2, Inner - 4, Inner - 4);
            _thumbnail = UiKit.Add<UISprite>(_card);
            _thumbnail.isInteractive = false;
            _name = kit.Label(_card, "", 12, false, UiKit.Light, Edge, Edge + Inner + 6, Inner, 48, UIHorizontalAlignment.Left);
            _card.isVisible = false;
        }

        /// <summary>Called in every frame. True when a picture was taken, because only one can be taken in a frame.</summary>
        public bool Show(PrefabInfo info)
        {
            if (_card.isVisible) Place();
            if (info != _next) { _next = info; _since = Time.realtimeSinceStartup; }
            if (info == _shown || Time.realtimeSinceStartup - _since < Rest) return false;
            _shown = info;
            if (info == null) { _card.isVisible = false; return false; }
            bool taken = !Pictures.LargeKnown(info);
            if (taken) Pictures.TakeLarge(info, Mathf.RoundToInt((Inner - 4) * _kit.Scale));
            Texture2D picture = Pictures.LargeOf(info);
            bool own = picture == null && Lists.HasPicture(info);
            _model.isVisible = picture != null;
            if (picture != null) _model.texture = picture;
            _thumbnail.isVisible = own;
            if (own) Thumbnail(info);
            _name.text = Lists.Title(info);
            _card.isVisible = true;
            Place();
            return taken;
        }

        /// <summary>The picture that comes with the asset, when none can be taken of its model.</summary>
        private void Thumbnail(PrefabInfo info)
        {
            _thumbnail.atlas = info.m_Atlas;
            _thumbnail.spriteName = info.m_Thumbnail;
            Rect part = info.m_Atlas[info.m_Thumbnail].region;
            Texture all = info.m_Atlas.texture;
            float wide = all == null ? 1f : part.width * all.width, tall = all == null ? 1f : part.height * all.height;
            float scale = (Inner - 8) / Mathf.Max(wide, tall);
            _kit.Put(_thumbnail, Edge + (Inner - wide * scale) / 2f, Edge + (Inner - tall * scale) / 2f, wide * scale, tall * scale);
        }

        /// <summary>To the right of the window, or to the left when there is no room.</summary>
        private void Place()
        {
            float at = _root.absolutePosition.x;
            bool left = at + Panel.Width + Gap + Width > _root.GetUIView().GetScreenResolution().x && at >= Gap + Width;
            if (left == _left) return;
            _left = left;
            _kit.Put(_card, left ? -Gap - Width : Panel.Width + Gap, 0, Width, Height);
        }
    }
}
