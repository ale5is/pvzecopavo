using System;
using UnityEngine;

/// <summary>
/// Scene-lifetime provider for the transient chat overlay. The owning UIManager
/// keeps it registered while OutChatView is inactive.
/// </summary>
public static class OutChatMessagePresentationRegistry
{
    private static IOutChatMessagePresentation current;

    public static IOutChatMessagePresentation Current
    {
        get
        {
            if (current is UnityEngine.Object currentObject && currentObject == null)
                current = null;
            return current;
        }
    }

    public static bool Register(IOutChatMessagePresentation provider)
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

    public static void Unregister(IOutChatMessagePresentation provider)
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
