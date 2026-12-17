/// <summary>
/// Presentation port for the current weather/time panel.
/// </summary>
public interface IWeatherPresentation
{
    void UpdateTime(int time);
    void UpdateWeather();
    void UpdateWeatherReport();
}
