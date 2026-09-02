using MioModdingUtils;
using System.Text.Json.Nodes;

while (true)
{
    string? mode = null;
    while (mode == null)
    {
        Console.WriteLine("Do you wish to decompile or compile a gin?");
        Console.WriteLine("1 - Decompile");
        Console.WriteLine("2 - Compile");
        string? possibleMode = Console.ReadLine();
        if (possibleMode == "1" || possibleMode == "2")
        {
            mode = possibleMode;
        }
    }
    if (mode == "1")
    {
        string? path = null;
        while (path == null)
        {
            Console.WriteLine("What is the path of the gin file you would like to decompile?");
            path = Console.ReadLine();
        }
        string? outputPath = null;
        while (outputPath == null)
        {
            Console.WriteLine("Where would you like the decompiled files to go?");
            outputPath = Console.ReadLine();
        }
        FileStream stream = File.OpenRead(path);
        GinFile decompileFile = GinFile.Decompile(stream);
        if (!Directory.Exists(outputPath)) 
        {
            Directory.CreateDirectory(outputPath);
        }
        foreach (var i in decompileFile.entries)
        {
            var path2 = Path.Combine(outputPath, i.Value.name + i.Value.type.extension);
            Directory.CreateDirectory(new FileInfo(path2).DirectoryName!);
            File.WriteAllBytes(path2, i.Value.data);
        }
    }
    if (mode == "2")
    {
        string? path = null;
        while (path == null)
        {
            Console.WriteLine("What is the path of the folder containing the files you would like to pack into a gin?");
            path = Console.ReadLine();
        }
        string? outputPath = null;
        while (outputPath == null)
        {
            Console.WriteLine("What is the filepath you would like the output gin to be at?");
            outputPath = Console.ReadLine();
        }
        Console.WriteLine("Compiling");
        GinFile compileFile = new GinFile(Path.GetFileName(outputPath));
        foreach (var i in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(i) == "ARCHIVE_METADATA.json") continue;
            compileFile.AddEntry(new GinFile.GinEntry(i.Remove(0, path.Length+1), 0, File.ReadAllBytes(i)));
        }
        var metadataPath = Path.Combine(path, "ARCHIVE_METADATA.json");
        if (File.Exists(metadataPath))
        {
            compileFile.LoadMetadata(metadataPath);
        }
        File.WriteAllBytes(outputPath, compileFile.Compile());
        Console.WriteLine();
        Console.WriteLine();
        Console.WriteLine();
        Console.WriteLine();
    }
}