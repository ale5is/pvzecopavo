/// <summary>
/// Text output surface for the frame-rate display.
/// </summary>
public interface IFpsDisplayView
{
    bool HasText { get; }
    void ResolveText();
    void SetText(string value);
}
