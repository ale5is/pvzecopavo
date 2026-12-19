using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Exercises persistent chat history creation and layout in PlayMode, including
/// messages appended while the ChatBox ancestor is inactive.
/// </summary>
public sealed class ChatTextHistoryPresentationPlayModeSmokeTest
{
    private const string ChatTextPrefabGuid = "be2bbbedf8f3a19478081b8a11f7ae61";
    private GameObject testParent;

    [UnityTest]
    public IEnumerator HistoryQueuedWhileChatBoxInactiveSurvivesReopenAndRetainsLayoutAndClear()
    {
        yield return new EnterPlayMode();

        string prefabPath = AssetDatabase.GUIDToAssetPath(ChatTextPrefabGuid);
        Assert.IsFalse(string.IsNullOrEmpty(prefabPath), "The original ChatTextPrefab GUID must resolve after entering PlayMode.");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        Assert.IsNotNull(prefab, "The original ChatTextPrefab asset must be available after entering PlayMode.");
        Assert.IsNotNull(prefab.GetComponent<ChatText>(), "ChatTextPrefab must retain its ChatText component.");

        GameObject parent = testParent = new GameObject("ChatHistoryInactiveChatBoxTest", typeof(RectTransform));
        GameObject providerObject = new GameObject("ChatTextGroupHistoryProviderTest", typeof(RectTransform));
        providerObject.transform.SetParent(parent.transform, false);
        ChatTextGroupPresentationAdapter adapter = providerObject.AddComponent<ChatTextGroupPresentationAdapter>();
        BindingFlags adapterFlags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(ChatTextGroupPresentationAdapter).GetField("rectTransform", adapterFlags)
            .SetValue(adapter, providerObject.GetComponent<RectTransform>());
        typeof(ChatTextGroupPresentationAdapter).GetField("chatTextPrefab", adapterFlags)
            .SetValue(adapter, prefab);
        ChatTextGroup provider = providerObject.AddComponent<ChatTextGroup>();

        parent.SetActive(false);
        for (int i = 0; i < 20; i++)
            provider.InputContent("history message " + i);
        provider.InputContent("colored history message", new Color32(12, 34, 56, 255));

        Assert.IsFalse(parent.activeInHierarchy, "The ChatBox ancestor must remain inactive while history is appended.");
        yield return null;
        Assert.AreEqual(20, providerObject.transform.childCount,
            "The history provider must trim to the 20-message cap even while inactive.");
        yield return null;

        ChatText[] messages = providerObject.GetComponentsInChildren<ChatText>(true);
        Assert.AreEqual(20, messages.Length);
        Assert.AreEqual("history message 1", messages[0].text.text, "The oldest message must be trimmed first.");
        Assert.AreEqual("colored history message", messages[19].text.text);
        Assert.AreEqual((Color)new Color32(12, 34, 56, 255), messages[19].text.color);
        Assert.GreaterOrEqual(provider.RectTransform.rect.height, 1000f,
            "Twenty minimum-height messages must expand the scrollable history beyond its 400px base.");
        FieldInfo scrollField = typeof(ChatTextGroup).GetField("scroll", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(scrollField);
        Assert.Greater((int)scrollField.GetValue(provider), 0,
            "Twenty messages must produce a positive scroll range.");

        parent.SetActive(true);
        Assert.IsTrue(messages.All(message => message.gameObject.activeInHierarchy),
            "Messages queued while ChatBox was inactive must become visible when it reopens.");

        MethodInfo setScroll = typeof(ChatTextGroup).GetMethod("SetScroll", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(setScroll);
        setScroll.Invoke(provider, new object[] { 1 });
        Assert.AreEqual(-275f, provider.RectTransform.localPosition.y,
            "The first scroll step must preserve the existing 50px offset from -225px.");

        provider.Clear();
        Assert.AreEqual(400f, provider.RectTransform.rect.height,
            "Clear must restore the 400px base height.");
        Assert.AreEqual(-225f, provider.RectTransform.localPosition.y,
            "Clear must reset the scroll position.");

        yield return null;
        Assert.AreEqual(0, providerObject.transform.childCount,
            "Clear must remove all history message objects after Unity processes delayed destruction.");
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
