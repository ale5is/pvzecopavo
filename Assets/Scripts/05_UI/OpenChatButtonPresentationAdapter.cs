using UnityEngine;

/// <summary>Owns visibility of the OpenChatBtn GameObject without a cross-Canvas reference.</summary>
public sealed class OpenChatButtonPresentationAdapter : MonoBehaviour, IOpenChatButtonPresentation
{
    public void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
    }
}
