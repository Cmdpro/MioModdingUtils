using MioModdingUtils;

GinFile file = new GinFile("assets_override.gin");
file.AddEntry(new GinFile.GinEntry("texture_42", 0, File.ReadAllBytes("texture_42.dds")));
File.WriteAllBytes("assets_override.gin", file.Compile());