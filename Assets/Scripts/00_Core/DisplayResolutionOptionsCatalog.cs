using System.Collections.Generic;
using UnityEngine;

/// <summary>Builds and navigates the desktop/mobile resolution choices without owning UI or applying display settings.</summary>
public static class DisplayResolutionOptionsCatalog
{
    private static readonly Vector2Int[] WindowedPresets =
    {
        new Vector2Int(800, 600),
        new Vector2Int(1024, 768),
        new Vector2Int(1280, 720),
        new Vector2Int(1280, 800),
        new Vector2Int(1366, 768),
        new Vector2Int(1440, 900),
        new Vector2Int(1600, 900),
        new Vector2Int(1680, 1050),
        new Vector2Int(1920, 1080),
        new Vector2Int(2560, 1080),
        new Vector2Int(2560, 1440),
        new Vector2Int(3440, 1440),
        new Vector2Int(3840, 2160)
    };

    private static readonly Vector2Int[] FallbackPresets =
    {
        new Vector2Int(1280, 720),
        new Vector2Int(1366, 768),
        new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080)
    };

    public static void Build(
        List<Vector2Int> destination,
        bool mobile,
        bool fullscreen,
        Resolution[] supported,
        Vector2Int currentResolution,
        int desktopWidth,
        int desktopHeight)
    {
        if (destination == null)
            return;

        destination.Clear();
        if (mobile)
        {
            MobileDisplayResolution.AppendOptions(destination);
            return;
        }

        if (supported != null)
        {
            for (int i = 0; i < supported.Length; i++)
                Add(destination, supported[i].width, supported[i].height, fullscreen, desktopWidth, desktopHeight);
        }

        Add(destination, currentResolution.x, currentResolution.y, fullscreen, desktopWidth, desktopHeight);

        if (!fullscreen)
        {
            for (int i = 0; i < WindowedPresets.Length; i++)
                Add(destination, WindowedPresets[i].x, WindowedPresets[i].y, false, desktopWidth, desktopHeight);
        }

        if (destination.Count == 0)
        {
            for (int i = 0; i < FallbackPresets.Length; i++)
                Add(destination, FallbackPresets[i].x, FallbackPresets[i].y, fullscreen, desktopWidth, desktopHeight);
        }

        destination.Sort((left, right) =>
        {
            int widthOrder = left.x.CompareTo(right.x);
            return widthOrder != 0 ? widthOrder : left.y.CompareTo(right.y);
        });
    }

    public static int FindIndex(IList<Vector2Int> options, int width, int height)
    {
        if (options == null)
            return -1;

        for (int i = 0; i < options.Count; i++)
        {
            if (options[i].x == width && options[i].y == height)
                return i;
        }

        return -1;
    }

    public static int FindClosestIndex(IList<Vector2Int> options, int width, int height)
    {
        if (options == null || options.Count == 0)
            return -1;

        int bestIndex = 0;
        long bestDistance = long.MaxValue;
        for (int i = 0; i < options.Count; i++)
        {
            long distance = System.Math.Abs((long)options[i].x - width) +
                System.Math.Abs((long)options[i].y - height);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    public static bool TryCycle(
        IList<Vector2Int> options,
        int currentWidth,
        int currentHeight,
        int direction,
        out Vector2Int selected)
    {
        selected = default(Vector2Int);
        if (options == null || options.Count == 0)
            return false;

        int currentIndex = FindIndex(options, currentWidth, currentHeight);
        if (currentIndex < 0)
            currentIndex = FindClosestIndex(options, currentWidth, currentHeight);

        int nextIndex = (currentIndex + direction + options.Count) % options.Count;
        selected = options[nextIndex];
        return true;
    }

    private static void Add(
        List<Vector2Int> destination,
        int width,
        int height,
        bool fullscreen,
        int desktopWidth,
        int desktopHeight)
    {
        if (width < 800 || height < 600)
            return;

        if (!fullscreen && (width > desktopWidth || height > desktopHeight))
            return;

        Vector2Int option = new Vector2Int(width, height);
        if (!destination.Contains(option))
            destination.Add(option);
    }
}
