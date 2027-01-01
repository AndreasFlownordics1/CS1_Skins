using System;
using System.Reflection;
using ICities;
using UnityEngine;

[assembly: AssemblyTitle("CS1_Skins")]
[assembly: AssemblyVersion("0.2.3." + CS1Skins.Mod.Copy)]

namespace CS1Skins
{
    public class Mod : IUserMod
    {
        /// <summary>
        /// The end of the version. The game takes two files with the same name and version for one, and then only the copy from the Workshop is
        /// there, also when that one is turned off. So the copy that install.ps1 puts in Addons\Mods has a version of its own.
        /// </summary>
#if WORKSHOP
        internal const string Copy = "0";
#else
        internal const string Copy = "1";
#endif

        public string Name { get { return Text.Name; } }
        public string Description { get { return Text.Description; } }

        public void OnEnabled()
        {
            if (LoadingManager.exists && LoadingManager.instance.m_loadingComplete) Loading.Opened();
        }

        public void OnDisabled() { Loading.Leave(); }

        public static void Log(string message) { Debug.Log("[CS1_Skins] " + message); }

        public static void Fail(string message, Exception e)
        {
            Debug.LogError("[CS1_Skins] " + message);
            Debug.LogException(e);
        }
    }

    public class Loading : LoadingExtensionBase
    {
        public override void OnLevelLoaded(LoadMode mode)
        {
            base.OnLevelLoaded(mode);
            bool city = mode == LoadMode.NewGame || mode == LoadMode.LoadGame || mode == LoadMode.NewGameFromScenario || mode == LoadMode.LoadScenario;
            if (city) Opened();
        }

        public override void OnLevelUnloading()
        {
            Leave();
            base.OnLevelUnloading();
        }

        public static void Opened() { Controller.Begin(); }
        public static void Leave() { Controller.Stop(); }
    }
}
