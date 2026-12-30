/// <summary>
/// Command contract for deriving global gameplay effects from current weather and world state.
/// </summary>
public interface IGlobalEffectStateUpdater
{
    void RefreshFromWeather(IWeatherStateProvider weatherState);
}
