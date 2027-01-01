using System.Collections.Generic;
using CS1Skins;

namespace NetworkSkins.Skins
{
    /// <summary>The look of one network, under the names Roads and Select already call.</summary>
    public class NetworkSkin
    {
        public readonly NetInfo Prefab;
        internal List<Part> _modifiers;
        public BuildingInfo m_bridgePillarInfo;
        public BuildingInfo m_middlePillarInfo;
        public CustomDataCollection m_CustomDatas;
        /// <summary>Hide Crosswalks reads this.</summary>
        public bool m_nodeMarkingsHidden;
        public int UseCount;
        internal Look Look;

        public NetworkSkin(NetInfo prefab, List<Part> modifiers)
        {
            Prefab = prefab;
            _modifiers = Part.CopyList(modifiers);
            Look = Manager.FindOrMake(prefab, _modifiers);
            TakeFromLook();
        }

        internal NetworkSkin(Look look)
        {
            Look = look;
            Prefab = look != null ? look.Prefab : null;
            _modifiers = look != null ? Part.CopyList(look.Parts) : new List<Part>();
            TakeFromLook();
        }

        public static NetworkSkin GetMatchingSkinFromList(List<NetworkSkin> skins, NetInfo prefab, List<Part> modifiers)
        {
            if (skins == null) return null;
            for (int i = 0; i < skins.Count; i++)
                if (skins[i] != null && skins[i].Prefab == prefab && Part.SameList(skins[i]._modifiers, modifiers)) return skins[i];
            return null;
        }

        internal void TakeFromLook()
        {
            if (Look == null) return;
            m_bridgePillarInfo = Look.BridgePillar;
            m_middlePillarInfo = Look.MiddlePillar;
            UseCount = Look.UseCount;
            m_nodeMarkingsHidden = Look.HideNodeMarks;
            if (Look.Custom != null)
            {
                m_CustomDatas = new CustomDataCollection();
                m_CustomDatas.Raw = Look.Custom;
            }
        }
    }

    public class CustomDataCollection
    {
        public string Raw;
        public object this[int index] { get { return Raw; } }
    }
}
