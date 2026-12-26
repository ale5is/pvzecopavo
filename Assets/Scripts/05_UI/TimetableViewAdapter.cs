using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class TimetableViewAdapter : MonoBehaviour, ITimetableView
{
    [SerializeField] private Text timeText;
    [SerializeField] private Text weatherText;
    [SerializeField] private Text temperatureText;
    [SerializeField] private Text windText;
    [SerializeField] private Transform windPointer;
    [SerializeField] private Image temperatureMeter;
    [SerializeField] private Image currentWeather;
    [SerializeField] private Image nextWeather;
    [SerializeField] private Text nextWeatherText;
    [SerializeField] private Image nextWeather2;
    [SerializeField] private Text nextWeather2Text;

    public bool HasWindPointer => windPointer != null;
    public bool HasCurrentWeatherTargets => weatherText != null && windText != null && currentWeather != null;
    public bool HasTemperatureTargets => temperatureMeter != null && temperatureText != null;

    public void SetWindAngle(float angle)
    {
        if (windPointer != null)
            windPointer.eulerAngles = new Vector3(0f, 0f, angle);
    }

    public void SetTimeText(string value)
    {
        if (timeText != null)
            timeText.text = value;
    }

    public void SetCurrentWeather(string weather, Sprite icon, string wind)
    {
        if (!HasCurrentWeatherTargets)
            return;

        weatherText.text = weather;
        currentWeather.sprite = icon;
        windText.text = wind;
    }

    public void ClearWeatherReportText()
    {
        if (nextWeatherText != null)
            nextWeatherText.text = "";
        if (nextWeather2Text != null)
            nextWeather2Text.text = "";
    }

    public void SetWeatherReport(int slot, Sprite icon, string text, bool updateIcon)
    {
        Image image;
        Text label;
        if (slot == 0)
        {
            image = nextWeather;
            label = nextWeatherText;
        }
        else if (slot == 1)
        {
            image = nextWeather2;
            label = nextWeather2Text;
        }
        else
        {
            return;
        }

        if (image == null || label == null)
            return;

        if (updateIcon)
            image.sprite = icon;
        label.text = text;
    }

    public void SetTemperature(Color color, float fillAmount, string value)
    {
        if (!HasTemperatureTargets)
            return;

        temperatureMeter.color = color;
        temperatureMeter.fillAmount = fillAmount;
        temperatureText.text = value;
    }
}
