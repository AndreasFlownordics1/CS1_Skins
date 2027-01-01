using System.Collections.Generic;
using CS1Skins;
using UnityEngine;

namespace NetworkSkins.Skins
{
    public class NetworkSkinManager : MonoBehaviour
    {
        private static NetworkSkinManager _instance;
        public static NetworkSkin[] SegmentSkins;
        public static NetworkSkin[] NodeSkins;
        public readonly List<NetworkSkin> AppliedSkins = new List<NetworkSkin>();
        private readonly Dictionary<Look, NetworkSkin> _made = new Dictionary<Look, NetworkSkin>();

        public static NetworkSkinManager instance
        {
            get { return Ensure(); }
        }

        public static NetworkSkinManager Ensure()
        {
            if (_instance == null)
            {
                GameObject g = new GameObject("NetworkSkinManager");
                Object.DontDestroyOnLoad(g);
                _instance = g.AddComponent<NetworkSkinManager>();
            }
            return _instance;
        }

        public void Awake()
        {
            SegmentSkins = new NetworkSkin[NetManager.instance.m_segments.m_buffer.Length];
            NodeSkins = new NetworkSkin[NetManager.instance.m_nodes.m_buffer.Length];
        }

        /// <summary>The game's lists can have been made longer or shorter since the last city.</summary>
        private void Fit()
        {
            if (SegmentSkins == null || SegmentSkins.Length != NetManager.instance.m_segments.m_buffer.Length || NodeSkins.Length != NetManager.instance.m_nodes.m_buffer.Length) Awake();
        }

        public void Take()
        {
            AppliedSkins.Clear();
            _made.Clear();
            Fit();
            for (int i = 0; i < SegmentSkins.Length; i++) SegmentSkins[i] = null;
            for (int i = 0; i < NodeSkins.Length; i++) NodeSkins[i] = null;
            for (int i = 0; i < Manager.Applied.Count; i++)
            {
                NetworkSkin skin = new NetworkSkin(Manager.Applied[i]);
                _made[Manager.Applied[i]] = skin;
                AppliedSkins.Add(skin);
            }
            if (Manager.SegmentLooks != null)
                for (int i = 0; i < Manager.SegmentLooks.Length; i++)
                    if (Manager.SegmentLooks[i] != null && _made.ContainsKey(Manager.SegmentLooks[i]))
                        SegmentSkins[i] = _made[Manager.SegmentLooks[i]];
            if (Manager.NodeLooks != null)
                for (int i = 0; i < Manager.NodeLooks.Length; i++)
                    if (Manager.NodeLooks[i] != null && _made.ContainsKey(Manager.NodeLooks[i]))
                        NodeSkins[i] = _made[Manager.NodeLooks[i]];
        }

        public void Clear()
        {
            AppliedSkins.Clear();
            _made.Clear();
            if (SegmentSkins != null) for (int i = 0; i < SegmentSkins.Length; i++) SegmentSkins[i] = null;
            if (NodeSkins != null) for (int i = 0; i < NodeSkins.Length; i++) NodeSkins[i] = null;
        }

        public void PasteSegmentSkin(ushort segment, NetworkSkin skin)
        {
            Look look = skin != null ? skin.Look ?? Manager.FindOrMake(skin.Prefab, skin._modifiers) : null;
            Manager.PutSegment(segment, look);
            Take();
        }

        public void UpdateNodeSkin(ushort node, NetworkSkin skin)
        {
            Look look = skin != null ? skin.Look ?? Manager.FindOrMake(skin.Prefab, skin._modifiers) : null;
            Manager.PutNode(node, look);
            Take();
        }

        public void UsageRemoved(NetworkSkin skin)
        {
            if (skin == null || skin.Look == null) return;
            skin.Look.UseCount--;
        }

        public void Heard(ushort id, bool segment)
        {
            Fit();
            Look look = segment ? Manager.Segment(id) : Manager.Node(id);
            NetworkSkin skin = null;
            if (look != null && !_made.TryGetValue(look, out skin))
            {
                skin = new NetworkSkin(look);
                _made[look] = skin;
                AppliedSkins.Add(skin);
            }
            if (segment) SegmentSkins[id] = skin;
            else NodeSkins[id] = skin;
            API.NSAPI api = API.NSAPI.Instance;
            if (api == null) return;
            InstanceID instance = default(InstanceID);
            if (segment) instance.NetSegment = id;
            else instance.NetNode = id;
            api.OnSkinApplied(skin != null ? skin.m_CustomDatas : null, instance);
        }
    }
}
