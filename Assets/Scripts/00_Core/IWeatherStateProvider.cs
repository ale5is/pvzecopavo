/// <summary>
/// Read-only weather state consumed by presentation and world-view components.
/// </summary>
public interface IWeatherStateProvider
{
    bool TryGetCurrentTemperature(out float temperature);
    int Time { get; }
    int RainScale { get; }
    int SnowScale { get; }
    int HailScale { get; }
    int WindScale { get; }
    bool WindTowardRight { get; }
    bool IsThunder { get; }
}
