/// <summary>
/// Narrow view operations used by the multiplayer reconnect controller.
/// </summary>
public interface IReConnectPresentation
{
    void ClearPlayerNames();
    void AppendPlayerName(string name);
    void SetAnimationVisible(bool visible);
}
