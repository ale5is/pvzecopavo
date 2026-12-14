using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Canvas-owned adapter for the reusable BackPanel focus overlay.
/// </summary>
[DisallowMultipleComponent]
public sealed class UIFocusOverlayAdapter : MonoBehaviour, IUIFocusOverlay
{
    [SerializeField] private GameObject overlayRoot;
    [SerializeField] private Image overlayImage;

    public void Open(bool isBlack)
    {
        if (overlayRoot == null)
            return;

        if (overlayImage != null)
        {
            overlayImage.color = new Color(
                0f,
                0f,
                0f,
                isBlack ? 0.4f : 0f
            );
        }

        overlayRoot.SetActive(true);
    }

    public void Close()
    {
        if (overlayRoot == null)
            return;

        overlayRoot.SetActive(false);
        overlayRoot.transform.SetSiblingIndex(0);
    }
}
