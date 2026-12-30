/// <summary>
/// Narrow text-view contract used by the Relay code copy controller.
/// </summary>
public interface ICodeUIPresentation
{
    bool IsAvailable { get; }
    string Text { get; set; }
}
