namespace MioModdingUtils
{
    public class GinFile
    {

        public class GinEntry
        {
            public string name;
            public int flags;
            public byte[] data;
            public GinEntry(string name, int flags, byte[] data)
            {
                this.name = name;
                this.flags = flags;
                this.data = data;
            }
        }
    }
}
