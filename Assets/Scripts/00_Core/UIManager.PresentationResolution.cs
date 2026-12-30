using System.Linq;
using UnityEngine;

public partial class UIManager
{
    private void ResolveSetPanel()
    {
        SetPanel[] panels = GetComponentsInChildren<SetPanel>(true);
        if (panels.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one SetPanel controller in the Canvas hierarchy.", this);
        }
        else
        {
            setPanelOwner = panels[0];
        }
    }

    private void ResolveFrameDisplayVisibility()
    {
        IFrameDisplayVisibility[] providers = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IFrameDisplayVisibility>().ToArray();
        if (providers.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one FPS display visibility provider in the Canvas hierarchy.", this);
        }
        else
        {
            frameDisplayVisibilityOwner = providers[0];
        }
    }

    private void ResolveLVStartEffectPresentation()
    {
        ILVStartEffectPresentation[] providers = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<ILVStartEffectPresentation>()
            .Where(provider => provider is Behaviour behaviour && behaviour.enabled && behaviour.gameObject.activeInHierarchy).ToArray();
        if (providers.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one LVStartEF presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            lvStartEffectPresentationOwner = providers[0];
        }
    }

    private void ResolveBattlePlayerRosterPresentation()
    {
        IBattlePlayerRosterPresentation[] providers = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IBattlePlayerRosterPresentation>()
            .Where(provider => provider is Behaviour behaviour && behaviour.enabled && behaviour.gameObject.activeInHierarchy).ToArray();
        if (providers.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one battle-player-roster presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            battlePlayerRosterPresentationOwner = providers[0];
        }
    }

    private void ResolveMultiplayerCodePresentation()
    {
        IMultiplayerCodePresentation[] providers = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IMultiplayerCodePresentation>()
            .Where(provider => provider is Behaviour behaviour && behaviour.enabled && behaviour.gameObject.activeInHierarchy).ToArray();
        if (providers.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one Relay-code presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            multiplayerCodePresentationOwner = providers[0];
        }
    }

    private void ResolveFocusOverlay()
    {
        IUIFocusOverlay[] focusOverlays = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IUIFocusOverlay>().ToArray();
        if (focusOverlays.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one focus-overlay presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            focusOverlayOwner = focusOverlays[0];
        }
    }

    private void ResolveBattleEntryPresentation()
    {
        IBattleEntryPresentation[] battleEntryPresentations = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IBattleEntryPresentation>().ToArray();
        if (battleEntryPresentations.Length > 1)
        {
            Debug.LogError("[UIManager] Found more than one battle-entry presentation provider in the Canvas hierarchy.", this);
        }
        else if (battleEntryPresentations.Length == 1)
        {
            battleEntryPresentationOwner = battleEntryPresentations[0];
        }
    }

    private void ResolveOpenChatButtonPresentation()
    {
        IOpenChatButtonPresentation[] providers = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IOpenChatButtonPresentation>().ToArray();
        if (providers.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one OpenChatButton presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            openChatButtonPresentationOwner = providers[0];
        }
    }

    private void ResolveLogPanelPresentation()
    {
        ILogPanelPresentation[] providers = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<ILogPanelPresentation>().ToArray();
        if (providers.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one LogPanel presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            logPanelPresentationOwner = providers[0];
        }
    }

    private void ResolveConfirmPanelPresentation()
    {
        IConfirmPanelPresentation[] providers = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IConfirmPanelPresentation>().ToArray();
        if (providers.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one ConfirmPanel presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            confirmPanelPresentationOwner = providers[0];
        }
    }

    private void ResolveOverPanelPresentation()
    {
        IOverPanelPresentation[] providers = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IOverPanelPresentation>().ToArray();
        if (providers.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one OverPanel presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            overPanelPresentationOwner = providers[0];
        }
    }

    private void ResolveFadeEffectPresentation()
    {
        IFadeEffectPresentation[] providers = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IFadeEffectPresentation>().ToArray();
        if (providers.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one fade-effect presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            fadeEffectPresentationOwner = providers[0];
        }
    }

    private void ResolveOutChatMessagePresentation()
    {
        IOutChatMessagePresentation[] providers = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IOutChatMessagePresentation>().ToArray();
        if (providers.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one OutChat message presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            outChatMessagePresentationOwner = providers[0];
        }
    }

    private void ResolveChatTextHistoryPresentation()
    {
        IChatTextHistoryPresentation[] providers = GetComponentsInChildren<MonoBehaviour>(true)
            .OfType<IChatTextHistoryPresentation>().ToArray();
        if (providers.Length != 1)
        {
            Debug.LogError("[UIManager] Expected exactly one chat history presentation provider in the Canvas hierarchy.", this);
        }
        else
        {
            chatTextHistoryPresentationOwner = providers[0];
        }
    }
}
