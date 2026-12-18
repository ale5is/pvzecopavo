using UnityEngine;

/// <summary>
/// Canvas-owned adapter that keeps Relay code display behavior out of MultiplayerUI.
/// </summary>
[DisallowMultipleComponent]
public sealed class MultiplayerCodePresentationAdapter : MonoBehaviour, IMultiplayerCodePresentation
{
    [SerializeField] private CodeUI codeUI;

    private void OnEnable()
    {
        if (!MultiplayerCodePresentationRegistry.Register(this))
        {
            Debug.LogError("[MultiplayerCodePresentationAdapter] Another Relay code presenter already owns the registry.", this);
            enabled = false;
            return;
        }

        Hide();
    }

    private void OnDisable()
    {
        MultiplayerCodePresentationRegistry.Unregister(this);
    }

    public bool Show(string joinCode)
    {
        if (codeUI == null || !codeUI.Show(joinCode))
            return false;

        codeUI.gameObject.SetActive(true);
        return true;
    }

    public void Hide()
    {
        if (codeUI != null)
            codeUI.gameObject.SetActive(false);
    }
}
