using System.Collections.Generic;

public enum NetworkMessageRateChannel
{
    Connection,
    Game,
    Chat,
    Tool,
    Item
}

/// <summary>Tracks independent fixed-window message limits for each client and message channel.</summary>
public sealed class NetworkMessageRateService
{
    private sealed class Window
    {
        public float WindowStarted;
        public int Count;
    }

    private readonly Dictionary<NetworkMessageRateChannel, Dictionary<ulong, Window>> windowsByChannel = new();

    public bool TryConsume(
        NetworkMessageRateChannel channel,
        ulong clientId,
        int limit,
        float windowSeconds,
        float now)
    {
        if (!windowsByChannel.TryGetValue(channel, out var windows))
        {
            windows = new Dictionary<ulong, Window>();
            windowsByChannel.Add(channel, windows);
        }

        if (!windows.TryGetValue(clientId, out var window) ||
            now - window.WindowStarted >= windowSeconds ||
            now < window.WindowStarted)
        {
            window = new Window
            {
                WindowStarted = now,
                Count = 0
            };
            windows[clientId] = window;
        }

        if (window.Count >= limit)
            return false;

        window.Count++;
        return true;
    }

    public void RemoveClient(ulong clientId)
    {
        foreach (var windows in windowsByChannel.Values)
            windows.Remove(clientId);
    }

    public void Clear()
    {
        windowsByChannel.Clear();
    }
}
