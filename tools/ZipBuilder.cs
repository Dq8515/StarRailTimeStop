using System;
using System.IO;
using System.IO.Compression;

internal static class ZipBuilder
{
    private static int Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Usage: ZipBuilder.exe <sourceDirectory> <zipPath>");
            return 1;
        }

        string source = Path.GetFullPath(args[0]).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string zip = args[1];
        if (!Directory.Exists(source))
        {
            Console.Error.WriteLine("Source directory not found: " + source);
            return 1;
        }

        string parent = Path.GetDirectoryName(Path.GetFullPath(zip));
        if (!string.IsNullOrEmpty(parent))
        {
            Directory.CreateDirectory(parent);
        }
        if (File.Exists(zip))
        {
            File.Delete(zip);
        }

        string prefix = Path.GetFileName(source);
        string[] files = Directory.GetFiles(source, "*", SearchOption.AllDirectories);
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);

        using (FileStream stream = new FileStream(zip, FileMode.CreateNew, FileAccess.Write))
        using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            for (int i = 0; i < files.Length; i++)
            {
                string relative = files[i].Substring(source.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string entryName = prefix + "/" + relative.Replace(Path.DirectorySeparatorChar, '/').Replace(Path.AltDirectorySeparatorChar, '/');
                ZipArchiveEntry entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
                using (FileStream input = File.OpenRead(files[i]))
                using (Stream output = entry.Open())
                {
                    input.CopyTo(output);
                }
            }
        }

        Console.WriteLine("Created " + zip);
        return 0;
    }
}
