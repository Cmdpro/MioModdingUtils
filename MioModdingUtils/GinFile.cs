using EasyCompressor;
using K4os.Compression.LZ4;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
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
        public void LoadMetadata(string metadataPath)
        {
            List<byte> data = new List<byte>();
            List<byte> texturesMapDef = new List<byte>(0x28);
            List<byte> texturesMap = new List<byte>();
            List<byte> texturesMapStrings = new List<byte>();
            JsonObject? obj = JsonObject.Parse(File.ReadAllText(metadataPath)) as JsonObject;
            ulong afterDefs = 0x28 * 5;
            if (obj != null)
            {
                if (obj.ContainsKey("textures"))
                {
                    JsonObject? textures = obj["textures"] as JsonObject;
                    if (textures != null)
                    {
                        //HASH (uint64) STRPOINTER (uint64) PAD (uint64) INDEX (uint64)
                        texturesMapDef.Clear();
                        foreach (var i in textures)
                        {
                            ulong hash = 0;
                            string name = i.Key;
                            string value = ((string)i.Value);
                            texturesMap.AddRange(BitConverter.GetBytes(hash));
                            texturesMap.AddRange(BitConverter.GetBytes((uint)texturesMapStrings.LongCount()));
                            texturesMap.AddRange(BitConverter.GetBytes((ulong)0));
                            texturesMap.AddRange(BitConverter.GetBytes(entries.Keys.ToList().IndexOf(value)));
                            texturesMapStrings.AddRange(GetBytesForString(name, 64));
                        }
                        texturesMapDef.AddRange(BitConverter.GetBytes((uint)textures.Count));
                        texturesMapDef.AddRange(BitConverter.GetBytes((uint)0));
                        texturesMapDef.AddRange(BitConverter.GetBytes(afterDefs));
                    }
                }
            }
            data.AddRange(new byte[0x28]);
            data.AddRange(new byte[0x28]);
            data.AddRange(new byte[0x28]);
            data.AddRange(texturesMapDef);
            data.AddRange(new byte[0x28]);

            data.AddRange(texturesMap);
            data.AddRange(texturesMapStrings);
            AddEntry(new GinEntry("ARCHIVE_METADATA", 0, data.ToArray()));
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
        public static GinFile Decompile(Stream stream)
        {
            BinaryReader reader = new BinaryReader(stream, Encoding.UTF8, true);
            byte[] Proceed(int amount)
            {
                return reader.ReadBytes(amount);
            }

            //HEADER
            int ginMagic = 0x004E4947;
            Proceed(sizeof(int));
            int hVer = BitConverter.ToInt32(Proceed(sizeof(int)));
            Proceed(sizeof(int)*2);
            Proceed(sizeof(byte) * 16);
            Proceed(sizeof(int));
            string path = Encoding.UTF8.GetString(Proceed(sizeof(byte)*256));
            int entryCount = BitConverter.ToInt32(Proceed(sizeof(int)));
            Proceed(sizeof(long) * 2);

            GinFile ginFile = new GinFile(path)
            {
                ver = hVer
            };
            //ENTRIES
            for (int i = 0; i < entryCount; i++)
            {
                string name = Encoding.UTF8.GetString(Proceed(sizeof(byte) * 64)).Replace("\0", "");
                long offset = BitConverter.ToInt64(Proceed(sizeof(long)));
                int uncompressedSize = BitConverter.ToInt32(Proceed(sizeof(int)));
                int compressedSize = BitConverter.ToInt32(Proceed(sizeof(int)));
                int flags = BitConverter.ToInt32(Proceed(sizeof(int)));
                Proceed(sizeof(int) * 4);
                int ver = BitConverter.ToInt32(Proceed(sizeof(int)));
                Proceed(sizeof(byte) * 16);
                Proceed(sizeof(long) * 2);
                var pos = stream.Position;
                stream.Seek(offset, SeekOrigin.Begin);
                var compressedData = reader.ReadBytes(compressedSize <= 0 ? uncompressedSize : compressedSize);
                stream.Seek(pos, SeekOrigin.Begin);

                byte[] finalData = compressedData;
                if (uncompressedSize > 0)
                {
                    if ((flags & 16) >= 1)
                    {
                        ZstdSharpCompressor compressor = new ZstdSharpCompressor();
                        finalData = compressor.Decompress(compressedData);
                    }
                    if ((flags & 32) >= 1)
                    {
                        finalData = new byte[uncompressedSize];
                        int bytesDecoded = LZ4Codec.Decode(
                            compressedData, 0, compressedData.Length,
                            finalData, 0, uncompressedSize
                        );
                    }
                }
                if (compressedSize <= 0 && uncompressedSize <= 0)
                {
                    continue;
                }
                ginFile.AddEntry(new GinEntry(name, flags, finalData));
            }
            return ginFile;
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
            public GinEntryType type;
            public GinEntry(string name, int flags, byte[] data)
            {
                this.name = name;
                this.flags = flags;
                this.data = data;
                this.type = IdentifyType();
            }
            public GinEntryType IdentifyType()
            {
                int magic = BitConverter.ToInt32(data[0..sizeof(int)]);
                switch (magic)
                {
                    case 0x20534444:
                        return GinEntryType.DDSTexture;
                    default:
                        return GinEntryType.Unknown;
                }
            }
            public class GinEntryType
            {
                public static GinEntryType Unknown = new GinEntryType("");
                public static GinEntryType DDSTexture = new GinEntryType(".dds");

                public string extension;
                public GinEntryType(string extension) { this.extension = extension; }
            }
        }
    }
}
