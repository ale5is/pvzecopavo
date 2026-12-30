/// <summary>
/// Runtime capability exposed by the scene-owned global-light presentation component.
/// </summary>
public interface IGlobalLightContext
{
    bool LightingNotDark { get; set; }
    bool HasLight { get; }
    float Intensity { get; set; }
    void ResetAll();
    void InitIntensity();
    void TimeChange();
    void ThunderChange();
    void RainScaleChange(bool fade);
    void SnowScaleChange(bool fade);
    void HailScaleChange(bool fade);
}
