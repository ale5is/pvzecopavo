using System.IO;

public static class MapManagerSource
{
    public static string Read(string managerPath)
    {
        string directory = Path.GetDirectoryName(managerPath);
        string spatialQueriesPath = Path.Combine(directory, "MapManager.SpatialQueries.cs");
        return File.ReadAllText(managerPath) + "\n" + File.ReadAllText(spatialQueriesPath);
    }
}
