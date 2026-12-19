using UnityEngine;

/// <summary>
/// View port for the weather/time panel owned by Timetable.
/// </summary>
public interface ITimetableView
{
    bool HasWindPointer { get; }
    bool HasCurrentWeatherTargets { get; }
    bool HasTemperatureTargets { get; }

    void SetWindAngle(float angle);
    void SetTimeText(string value);
    void SetCurrentWeather(string weather, Sprite icon, string wind);
    void ClearWeatherReportText();
    void SetWeatherReport(int slot, Sprite icon, string text, bool updateIcon);
    void SetTemperature(Color color, float fillAmount, string value);
}
