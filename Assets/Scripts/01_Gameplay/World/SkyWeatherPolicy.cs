/// <summary>Pure weather-to-gameplay rules shared by the sky and map systems.</summary>
public static class SkyWeatherPolicy
{
    public static int GetTemperatureContribution(int rainScale, int snowScale, int hailScale)
    {
        if (rainScale > 0)
            return -rainScale;
        if (snowScale > 0)
            return -snowScale - 10;
        if (hailScale > 0)
            return -hailScale / 2;
        return 0;
    }

    public static bool IsDay(int time)
    {
        return time < 1110 && time > 360;
    }

    public static int GetShadowCount(bool isDay, int rainScale, bool gridIsShadow)
    {
        int count = 1;
        if (!isDay)
            count += 2;
        if (rainScale > 6)
            count++;
        if (gridIsShadow)
            count += 2;
        return count;
    }
}
