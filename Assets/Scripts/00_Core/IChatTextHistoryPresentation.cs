using UnityEngine;

/// <summary>
/// Receives persistent chat history messages for the in-game chat window.
/// </summary>
public interface IChatTextHistoryPresentation
{
    void InputContent(string content);
    void InputContent(string content, Color32 color);
}
