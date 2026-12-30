using System;
using System.IO;

public static class MapManagerSource
{
    public static string Read(string managerPath)
    {
        string directory = Path.GetDirectoryName(managerPath);
        string source = File.ReadAllText(managerPath);
        string[] partialPaths = Directory.GetFiles(directory, "MapManager.*.cs", SearchOption.TopDirectoryOnly);
        Array.Sort(partialPaths, StringComparer.Ordinal);
        foreach (string partialPath in partialPaths)
            source += "\n" + File.ReadAllText(partialPath);
        return source;
    }
}
