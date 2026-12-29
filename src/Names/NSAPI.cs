using System;
using System.Collections.Generic;
using System.Reflection;
using CS1Skins;
using UnityEngine;

namespace NetworkSkins.API
{
    public class NSAPI
    {
        public static NSAPI Instance;
        public List<NSImplementationWrapper> ImplementationWrappers = new List<NSImplementationWrapper>();

        public static void Enable()
        {
            Instance = new NSAPI();
        }

        public void AddImplementation(object impl)
        {
            NSImplementationWrapper wrapper = new NSImplementationWrapper(impl);
            if (wrapper.ID == null || wrapper.ID == "") return;
            wrapper.Index = ImplementationWrappers.Count;
            ImplementationWrappers.Add(wrapper);
        }

        public bool RemoveImplementation(object impl)
        {
            for (int i = 0; i < ImplementationWrappers.Count; i++)
                if (ImplementationWrappers[i] != null && ImplementationWrappers[i].Implemenation == impl)
                {
                    ImplementationWrappers[i] = null;
                    return true;
                }
            return false;
        }

        public int GetImplementationIndex(string implID)
        {
            for (int i = 0; i < ImplementationWrappers.Count; i++)
                if (ImplementationWrappers[i] != null && ImplementationWrappers[i].ID == implID) return i;
            return -1;
        }

        public NSImplementationWrapper GetImplementationWrapper(string id)
        {
            int i = GetImplementationIndex(id);
            return i < 0 ? null : ImplementationWrappers[i];
        }

        public object GetSegmentSkinData(int implIndex, ushort segmentID)
        {
            NetworkSkins.Skins.NetworkSkin skin = NetworkSkins.Skins.NetworkSkinManager.SegmentSkins[segmentID];
            return skin != null && skin.m_CustomDatas != null ? skin.m_CustomDatas.Raw : null;
        }

        public object GetNodeSkinData(int implIndex, ushort nodeID)
        {
            NetworkSkins.Skins.NetworkSkin skin = NetworkSkins.Skins.NetworkSkinManager.NodeSkins[nodeID];
            return skin != null && skin.m_CustomDatas != null ? skin.m_CustomDatas.Raw : null;
        }

        public void OnControllerChanged(string implID) { }

        public void OnSkinApplied(NetworkSkins.Skins.CustomDataCollection data, InstanceID id)
        {
            for (int i = 0; i < ImplementationWrappers.Count; i++)
                if (ImplementationWrappers[i] != null) ImplementationWrappers[i].OnSkinApplied(data != null ? data.Raw : null, id);
        }
    }

    public class NSImplementationWrapper
    {
        public object Implemenation;
        public int Index;
        public string ID;

        public NSImplementationWrapper(object impl)
        {
            Implemenation = impl;
            ID = Ask<string>(impl, "get_ID");
            object index = Ask<object>(impl, "get_Index");
            if (index is int) Index = (int)index;
        }

        public void OnSkinApplied(object data, InstanceID id)
        {
            Call(Implemenation, "OnSkinApplied", data, id);
        }

        private static T Ask<T>(object impl, string name)
        {
            try
            {
                PropertyInfo p = impl.GetType().GetProperty(name.StartsWith("get_") ? name.Substring(4) : name);
                if (p != null) return (T)p.GetValue(impl, null);
                MethodInfo m = impl.GetType().GetMethod(name);
                if (m != null) return (T)m.Invoke(impl, null);
            }
            catch (Exception) { }
            return default(T);
        }

        private static void Call(object impl, string name, object a, object b)
        {
            try
            {
                MethodInfo m = impl.GetType().GetMethod(name);
                if (m != null) m.Invoke(impl, new object[] { a, b });
            }
            catch (Exception e) { Debug.Log("[CS1_Skins] Adaptive Networks: " + e.Message); }
        }
    }
}
