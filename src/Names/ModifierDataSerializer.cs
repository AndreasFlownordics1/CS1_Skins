using System.Collections.Generic;
using CS1Skins;

namespace NetworkSkins.Skins.Serialization
{
    public static class ModifierDataSerializer
    {
        public static byte[] Serialize(List<Part> modifiers)
        {
            return Record.WriteParts(modifiers);
        }

        public static List<Part> Deserialize(byte[] data)
        {
            return Record.ReadParts(data);
        }
    }
}
