using UnityEngine;

/// <summary>Resolves weather state and forecast values into the original timetable labels and icons.</summary>
public static class TimetableWeatherCatalog
{
    public static CurrentWeatherPresentation ResolveCurrent(IWeatherStateProvider state, NormalSpriteCatalog sprites)
    {
        if (state == null)
            return default(CurrentWeatherPresentation);

        string label;
        Sprite icon;
        int rain = state.RainScale;
        int snow = state.SnowScale;
        int hail = state.HailScale;

        if (state.IsThunder)
        {
            label = "雷雨";
            icon = sprites != null ? sprites.ThunderRain : null;
        }
        else if (rain > 0)
        {
            label = rain <= 4 ? "小雨" : rain <= 7 ? "中雨" : "大雨";
            icon = rain <= 4
                ? sprites != null ? sprites.SmallRain : null
                : sprites != null ? sprites.MidRain : null;
        }
        else if (snow > 0)
        {
            label = snow <= 4 ? "小雪" : snow <= 7 ? "中雪" : "大雪";
            icon = snow <= 4
                ? sprites != null ? sprites.SmallSnow : null
                : snow <= 7
                    ? sprites != null ? sprites.MidSnow : null
                    : sprites != null ? sprites.BigSnow : null;
        }
        else if (hail > 0)
        {
            label = hail <= 4 ? "轻雹" : hail <= 7 ? "中雹" : "重雹";
            icon = hail <= 4
                ? sprites != null ? sprites.SmallHail : null
                : hail <= 7
                    ? sprites != null ? sprites.MidHail : null
                    : sprites != null ? sprites.BigHail : null;
        }
        else
        {
            label = "晴朗";
            icon = sprites != null ? sprites.Clear : null;
        }

        return new CurrentWeatherPresentation(label, icon, state.WindScale.ToString());
    }

    public static WeatherReportPresentation ResolveReport(WeatherType type, int scale, NormalSpriteCatalog sprites)
    {
        string text = string.Empty;
        Sprite icon = null;
        bool updateIcon = false;

        switch (type)
        {
            case WeatherType.Nope:
                icon = sprites != null ? sprites.NoWeather : null;
                updateIcon = true;
                break;
            case WeatherType.Clear:
                icon = sprites != null ? sprites.Clear : null;
                updateIcon = true;
                break;
            case WeatherType.Rain:
                icon = sprites != null ? (scale <= 4 ? sprites.SmallRain : sprites.MidRain) : null;
                updateIcon = true;
                break;
            case WeatherType.Thunder:
                icon = sprites != null ? sprites.ThunderRain : null;
                updateIcon = true;
                break;
            case WeatherType.Snow:
                icon = sprites != null
                    ? scale <= 4 ? sprites.SmallSnow : scale <= 7 ? sprites.MidSnow : sprites.BigSnow
                    : null;
                updateIcon = true;
                break;
            case WeatherType.Wind:
                text = scale.ToString();
                icon = sprites != null ? sprites.Wind : null;
                updateIcon = true;
                break;
            case WeatherType.Hail:
                icon = sprites != null
                    ? scale <= 4 ? sprites.SmallHail : scale <= 7 ? sprites.MidHail : sprites.BigHail
                    : null;
                updateIcon = true;
                break;
        }

        return new WeatherReportPresentation(icon, text, updateIcon);
    }
}

public struct CurrentWeatherPresentation
{
    public string Label { get; }
    public Sprite Icon { get; }
    public string WindText { get; }

    public CurrentWeatherPresentation(string label, Sprite icon, string windText)
    {
        Label = label;
        Icon = icon;
        WindText = windText;
    }
}

public struct WeatherReportPresentation
{
    public Sprite Icon { get; }
    public string Text { get; }
    public bool UpdateIcon { get; }

    public WeatherReportPresentation(Sprite icon, string text, bool updateIcon)
    {
        Icon = icon;
        Text = text;
        UpdateIcon = updateIcon;
    }
}
