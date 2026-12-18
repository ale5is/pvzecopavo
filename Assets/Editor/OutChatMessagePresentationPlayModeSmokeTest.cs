using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Exercises actual OutChatTextGroup message creation only in PlayMode, where
/// its delayed Destroy(message, lifetime) calls are valid runtime operations.
/// </summary>
public sealed class OutChatMessagePresentationPlayModeSmokeTest
{
    private const string ChatTextPrefabGuid = "be2bbbedf8f3a19478081b8a11f7ae61";
    private GameObject testParent;

    [UnityTest]
    public IEnumerator MessagesQueuedUnderInactiveParentBecomeVisibleWhenParentReopens()
    {
        yield return new EnterPlayMode();

        string prefabPath = AssetDatabase.GUIDToAssetPath(ChatTextPrefabGuid);
        Assert.IsFalse(string.IsNullOrEmpty(prefabPath), "The original ChatTextPrefab GUID must resolve after entering PlayMode.");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        Assert.IsNotNull(prefab, "The original ChatTextPrefab asset must be available after entering PlayMode.");
        Assert.IsNotNull(prefab.GetComponent<ChatText>(), "ChatTextPrefab must retain its ChatText component.");

        GameObject parent = testParent = new GameObject("OutChatInactiveParentPlayModeTest");
        GameObject providerObject = new GameObject("OutChatProviderPlayModeTest");
        providerObject.transform.SetParent(parent.transform, false);
        OutChatTextGroup provider = providerObject.AddComponent<OutChatTextGroup>();
        provider.ChatTextPrefab = prefab;

        parent.SetActive(false);
        provider.InputContent("queued while inactive");
        provider.InputContent("colored while inactive", new Color32(12, 34, 56, 255));

        Assert.IsFalse(parent.activeInHierarchy, "The parent must remain inactive while messages are appended.");
        Assert.AreEqual(1, parent.transform.childCount, "The provider must remain beneath its parent.");
        Assert.AreEqual(2, providerObject.transform.childCount, "Both messages must be instantiated beneath the inactive provider.");
        ChatText[] messages = providerObject.GetComponentsInChildren<ChatText>(true);
        Assert.AreEqual(2, messages.Length);
        Assert.IsTrue(messages.All(message => message.gameObject.activeSelf), "New message objects must retain activeSelf while parent is inactive.");
        Assert.AreEqual("queued while inactive", messages[0].text.text);
        Assert.AreEqual("colored while inactive", messages[1].text.text);
        Assert.AreEqual((Color)new Color32(12, 34, 56, 255), messages[1].text.color);

        parent.SetActive(true);
        Assert.IsTrue(messages.All(message => message.gameObject.activeInHierarchy),
            "Messages queued while OutChatView was inactive must become active when it reopens.");

        // Let the production delayed-destroy calls execute in PlayMode before teardown.
        yield return null;
        Object.Destroy(parent);
        testParent = null;
        yield return null;
        yield return new ExitPlayMode();
    }

    [UnityTearDown]
    public IEnumerator RestoreEditModeAfterFailure()
    {
        if (Application.isPlaying)
        {
            if (testParent != null)
                Object.Destroy(testParent);
            yield return null;
            yield return new ExitPlayMode();
        }
    }
}
