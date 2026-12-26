/// <summary>Pure storage and clamping rules for player/team sun, moon and wallet balances.</summary>
public sealed class PlayerResourceLedger
{
    private float sunNum;
    private float moonNum;
    private float sunNumTeam;
    private float moonNumTeam;
    private bool sunInfinite;
    private int money;

    public bool SunInfinite
    {
        get => sunInfinite;
        set => sunInfinite = value;
    }

    public int Money => money;

    public float GetRawResource(bool isSun, bool isBlueTeam)
    {
        if (isSun)
            return isBlueTeam ? sunNumTeam : sunNum;
        return isBlueTeam ? moonNumTeam : moonNum;
    }

    public float GetResource(bool isSun, bool isBlueTeam)
    {
        float amount = GetRawResource(isSun, isBlueTeam);
        return amount < 10000f ? amount : 10000f;
    }

    public void SetResource(bool isSun, bool isBlueTeam, float value)
    {
        float maximum = value == 1000000f ? 1000000f : 10000f;
        float clamped = Clamp(value, 0f, maximum);

        if (isSun)
        {
            if (isBlueTeam) sunNumTeam = clamped;
            else sunNum = clamped;
        }
        else
        {
            if (isBlueTeam) moonNumTeam = clamped;
            else moonNum = clamped;
        }
    }

    public void SetMoney(int value)
    {
        money = Clamp(value, 0, 9999999);
    }

    private static float Clamp(float value, float minimum, float maximum)
    {
        if (value < minimum) return minimum;
        if (value > maximum) return maximum;
        return value;
    }

    private static int Clamp(int value, int minimum, int maximum)
    {
        if (value < minimum) return minimum;
        if (value > maximum) return maximum;
        return value;
    }
}
