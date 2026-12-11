using Shared.ByteParsing;

namespace Shared.GameFormats.Wwise.Hirc.V136.Shared
{
    public class PluginPropertyValue_V136
    {
        public uint PropertyId { get; set; }
        public byte RtpcAccum { get; set; }
        public float Value { get; set; }

        public static PluginPropertyValue_V136 ReadData(ByteChunk chunk)
        {
            var instance = new PluginPropertyValue_V136();
            instance.PropertyId = ReadVariableLengthUInt32(chunk);
            instance.RtpcAccum = chunk.ReadByte();
            instance.Value = chunk.ReadSingle();
            return instance;
        }

        // Wwise packs the property ID into 7-bit groups, most significant first, with the high bit set while more bytes follow
        private static uint ReadVariableLengthUInt32(ByteChunk chunk)
        {
            uint value = 0;
            byte currentByte;
            do
            {
                currentByte = chunk.ReadByte();
                value = (value << 7) | (uint)(currentByte & 0x7F);
            }
            while ((currentByte & 0x80) != 0);
            return value;
        }
    }
}
