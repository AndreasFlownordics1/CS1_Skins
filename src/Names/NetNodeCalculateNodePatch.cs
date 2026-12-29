namespace NetworkSkins.Patches._NetNode
{
    /// <summary>Roads calls this after it changes a node, so the node takes the skin of its main segment.</summary>
    public static class NetNodeCalculateNodePatch
    {
        public static void Prefix(ref NetNode __instance, ushort nodeID)
        {
            CS1Skins.Manager.SettleNode(nodeID);
        }
    }
}
