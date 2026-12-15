using SocketSave;

/// <summary>
/// Server-side network commands emitted by SkyManager for world state and spawns.
/// </summary>
public interface ISkyManagerNetworkCommands
{
    void SpawnLightning(LightingSpawn spawn);
    void SpawnSun(SunSpawn spawn);
    void SendWeatherCmd(WeatherChange command);
    void SendTimeCmd(TimeCmd command);
}
