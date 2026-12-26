/// <summary>Stable frame-rate presets persisted by SettingSave.FrameType.</summary>
public static class FrameRateCatalog
{
    public static FrameRateOption Resolve(int frameType)
    {
        switch (frameType)
        {
            case 0:
                return new FrameRateOption(0, 60, "60");
            case 1:
                return new FrameRateOption(1, 120, "120");
            case 2:
                return new FrameRateOption(2, 160, "160");
            case 3:
                return new FrameRateOption(3, 320, "320");
            case 4:
                return new FrameRateOption(4, -1, "Sin límite");
            case 5:
                return new FrameRateOption(5, 30, "30");
            default:
                return new FrameRateOption(0, 60, "60");
        }
    }
}

public struct FrameRateOption
{
    public int FrameType { get; }
    public int TargetFrameRate { get; }
    public string Label { get; }

    public FrameRateOption(int frameType, int targetFrameRate, string label)
    {
        FrameType = frameType;
        TargetFrameRate = targetFrameRate;
        Label = label;
    }
}
