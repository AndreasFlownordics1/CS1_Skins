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

        private static ushort FindSegment()
        {
            if (Camera.main == null) return 0;
            RaycastInput input = new RaycastInput(Camera.main.ScreenPointToRay(Input.mousePosition), Camera.main.farClipPlane);
            input.m_netService.m_itemLayers = ItemClass.Layer.Default | ItemClass.Layer.MetroTunnels;
            input.m_netService.m_service = ItemClass.Service.Road;
            input.m_ignoreTerrain = true;
            input.m_ignoreNodeFlags = NetNode.Flags.All;
            RaycastOutput output;
            if (RayCast(input, out output) && output.m_netSegment != 0) return output.m_netSegment;
            input.m_netService.m_service = ItemClass.Service.PublicTransport;
            if (RayCast(input, out output) && output.m_netSegment != 0) return output.m_netSegment;
            input.m_netService.m_service = ItemClass.Service.Beautification;
            if (RayCast(input, out output)) return output.m_netSegment;
            return 0;
        }

        private static bool UIOver()
        {
            return ColossalFramework.UI.UIView.IsInsideUI() ;
        }
    }
}
