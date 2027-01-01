using ColossalFramework;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>Picks a segment under the cursor while the Skins panel is open.</summary>
    public class SkinTool : ToolBase
    {
        protected override void Awake()
        {
            base.Awake();
            enabled = false;
        }

        protected override void OnToolUpdate()
        {
            base.OnToolUpdate();
            Controller.Hover = FindSegment();
            if (Input.GetMouseButtonDown(0) && !UIOver()) Controller.Click(Controller.Hover);
        }

        protected override void OnToolGUI(Event e)
        {
            base.OnToolGUI(e);
        }

        public override void RenderOverlay(RenderManager.CameraInfo cameraInfo)
        {
            base.RenderOverlay(cameraInfo);
            ushort id = Controller.Hover != 0 ? Controller.Hover : Controller.Chosen;
            if (id == 0 || !NetManager.exists) return;
            NetSegment segment = Singleton<NetManager>.instance.m_segments.m_buffer[id];
            Color color = Controller.Pipette ? new Color(0.4f, 0.7f, 1f, 0.6f) : new Color(0.85f, 0.72f, 0.49f, 0.7f);
            NetTool.RenderOverlay(cameraInfo, ref Singleton<NetManager>.instance.m_segments.m_buffer[id], color, color);
        }

        public static ushort Pick()
        {
            return FindSegment();
        }

        private static readonly ItemClass.Service[] Services = { ItemClass.Service.Road, ItemClass.Service.PublicTransport, ItemClass.Service.Beautification };

        private static ushort FindSegment()
        {
            Camera camera = Camera.main;
            if (camera == null || !NetManager.exists) return 0;
            Ray ray = camera.ScreenPointToRay(Input.mousePosition);
            InfoManager.InfoMode mode = Singleton<InfoManager>.instance.CurrentMode;
            ushort found = 0;
            float nearest = float.MaxValue;
            for (int i = 0; i < Services.Length; i++)
            {
                RaycastOutput output;
                if (!RayCast(Aim(ray, camera.farClipPlane, Services[i], LayersOf(mode)), out output) || output.m_netSegment == 0) continue;
                // A track over a road is nearer. Where they meet, the road comes first.
                float distance = Vector3.Distance(ray.origin, output.m_hitPos);
                if (distance > nearest - 1f) continue;
                nearest = distance;
                found = output.m_netSegment;
            }
            return found;
        }

        /// <summary>The game leaves out every segment unless it is told not to.</summary>
        public static RaycastInput Aim(Ray ray, float length, ItemClass.Service service, ItemClass.Layer layers)
        {
            RaycastInput input = new RaycastInput(ray, length);
            input.m_netService = new RaycastService(service, ItemClass.SubService.None, layers);
            input.m_ignoreSegmentFlags = NetSegment.Flags.None;
            return input;
        }

        /// <summary>Tunnels can only be picked where the game shows them, or a click on the ground would take one.</summary>
        public static ItemClass.Layer LayersOf(InfoManager.InfoMode mode)
        {
            if (mode == InfoManager.InfoMode.Underground) return ItemClass.Layer.MetroTunnels;
            if (mode == InfoManager.InfoMode.Transport || mode == InfoManager.InfoMode.Traffic || mode == InfoManager.InfoMode.TrafficRoutes || mode == InfoManager.InfoMode.Tours)
                return ItemClass.Layer.Default | ItemClass.Layer.MetroTunnels;
            return ItemClass.Layer.Default;
        }

        private static bool UIOver()
        {
            return ColossalFramework.UI.UIView.IsInsideUI() ;
        }
    }
}
