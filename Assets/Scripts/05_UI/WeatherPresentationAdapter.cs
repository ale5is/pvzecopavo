using UnityEngine;

[DisallowMultipleComponent]
public sealed class WeatherPresentationAdapter : MonoBehaviour, IWeatherPresentation
{
    [SerializeField] private Timetable timetable;

    public Timetable BoundTimetable => timetable;
    private void OnEnable()
    {
        if (!WeatherPresentationRegistry.Register(this))
        {
            Debug.LogError("A second WeatherPresentationAdapter was enabled. Only one active weather presentation provider is supported.", this);
            enabled = false;
        }
    }

    private void OnDisable()
    {
        WeatherPresentationRegistry.Unregister(this);
    }

    private void OnDestroy()
    {
        WeatherPresentationRegistry.Unregister(this);
    }

    public void UpdateTime(int time)
    {
        if (timetable != null)
            timetable.UpdateTime(time);
    }

    public void UpdateWeather()
    {
        if (timetable != null)
            timetable.UpdateWeather();
    }

    public void UpdateWeatherReport()
    {
        if (timetable != null)
            timetable.UpdateWeatherReport();
    }
}
