/// <summary>
/// Receives transient multiplayer chat messages for the in-game overlay.
/// </summary>
public interface IOutChatMessagePresentation
{
    void InputContent(string content);
    void InputContent(string content, UnityEngine.Color32 color);
}
