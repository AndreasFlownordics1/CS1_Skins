using System.Reflection;

[assembly: AssemblyTitle("NetworkSkins")]
// On the Workshop it has the version it has always had. The copy in Addons\Mods has a version of its own, for the reason that is told in Mod.cs.
#if WORKSHOP
[assembly: AssemblyVersion("1.3.9594.36333")]
#else
[assembly: AssemblyVersion("1.3.9594.36334")]
#endif

namespace NetworkSkins
{
    /// <summary>Only this file has this class. CS1_Skins starts it when the old mod is gone.</summary>
    public static class Ours
    {
        public static void Start()
        {
            NetworkSkins.API.NSAPI.Enable();
            NetworkSkins.Skins.NetworkSkinManager.Ensure();
        }
    }
}
