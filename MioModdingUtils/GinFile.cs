using EasyCompressor;
using System.Runtime.InteropServices;
using System.Text;
using static System.Net.Mime.MediaTypeNames;

namespace MioModdingUtils
{
    public class GinFile
    {
        public int ver = 2;
        public string path;
        public Dictionary<string, GinEntry> entries = new Dictionary<string, GinEntry>();
        public GinFile(string path)
        {
            this.path = path;
        }
        public void AddEntry(GinEntry entry)
        {
            entries.Add(entry.name, entry);
        }
        public byte[] Compile()
        {
            long sectionSize = 136;

            List<byte> bytes = new List<byte>();
            //HEADER
            int ginMagic = 0x004E4947;
            bytes.AddRange(BitConverter.GetBytes(ginMagic));
            bytes.AddRange(BitConverter.GetBytes(ver));
            bytes.AddRange(MemoryMarshal.AsBytes(new int[2].AsSpan()));
            bytes.AddRange(GetBytesForString("0000000000000000", 16));
            bytes.AddRange(BitConverter.GetBytes(0));
            bytes.AddRange(GetBytesForString(path, 256));
            bytes.AddRange(BitConverter.GetBytes(entries.Count));
            bytes.AddRange(MemoryMarshal.AsBytes(new long[2].AsSpan()));

            //ENTRIES
            long offset = bytes.Count + (entries.Count * sectionSize);
            List<byte> actualData = new List<byte>();
            foreach (var i in entries)
            {
                byte[] finalData = i.Value.data;
                int uncompressedSize = finalData.Length;
                int compressedSize = 0;
                if ((i.Value.flags & 16) >= 1)
                {
                    ZstdSharpCompressor compressor = new ZstdSharpCompressor();
                    compressor.Level = 3;
                    finalData = compressor.Compress(i.Value.data);
                    compressedSize = finalData.Length;
                }
                if ((i.Value.flags & 32) >= 1)
                {
                    LZ4Compressor compressor = new LZ4Compressor();
                    finalData = compressor.Compress(i.Value.data);
                    compressedSize = finalData.Length;
                }

                bytes.AddRange(GetBytesForString(i.Value.name, 64));
                bytes.AddRange(BitConverter.GetBytes(offset));
                bytes.AddRange(BitConverter.GetBytes(uncompressedSize));
                bytes.AddRange(BitConverter.GetBytes(compressedSize));
                bytes.AddRange(BitConverter.GetBytes(i.Value.flags));
                bytes.AddRange(MemoryMarshal.AsBytes(new int[4].AsSpan()));
                bytes.AddRange(BitConverter.GetBytes(i.Value.ver));
                bytes.AddRange(GetBytesForString("ffffffffffffffff", 16));
                bytes.AddRange(MemoryMarshal.AsBytes(new long[2].AsSpan()));

                actualData.AddRange(finalData);
                offset += finalData.LongLength;
            }
            bytes.AddRange(actualData);
            return bytes.ToArray();
        }
        private byte[] GetBytesForString(string str, int length)
        {
            return Encoding.UTF8.GetBytes(str.PadRight(length, '\0').Substring(0, length));
        }
        public class GinEntry
        {
            public string name;
            public int flags;
            public byte[] data;
            public int ver = 1;
            public GinEntry(string name, int flags, byte[] data)
            {
                this.name = name;
                this.flags = flags;
                this.data = data;
            }
        }
    }
}
