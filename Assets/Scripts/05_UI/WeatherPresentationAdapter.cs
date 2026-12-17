using UnityEngine;

[DisallowMultipleComponent]
public sealed class WeatherPresentationAdapter : MonoBehaviour, IWeatherPresentation
{
    [SerializeField] private Timetable timetable;

    public Timetable BoundTimetable => timetable;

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
