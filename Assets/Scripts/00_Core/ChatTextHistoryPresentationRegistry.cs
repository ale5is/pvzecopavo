using System;
using UnityEngine;

/// <summary>
/// Scene-lifetime owner for the persistent chat history presenter.
/// </summary>
public static class ChatTextHistoryPresentationRegistry
{
    private static IChatTextHistoryPresentation current;

    public static IChatTextHistoryPresentation Current
    {
        get
        {
            if (current is UnityEngine.Object currentObject && currentObject == null)
                current = null;
            return current;
        }
    }

    public static bool Register(IChatTextHistoryPresentation provider)
    {
        if (provider == null)
            return false;
        if (current is UnityEngine.Object currentObject && currentObject == null)
            current = null;
        if (current != null && !ReferenceEquals(current, provider))
            return false;
        current = provider;
        return true;
    }

    public static void Unregister(IChatTextHistoryPresentation provider)
    {
        if (ReferenceEquals(current, provider))
            current = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForSubsystemRegistration()
    {
        current = null;
    }
}
