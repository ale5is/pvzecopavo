using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ChatTextGroup : MonoBehaviour, IChatTextHistoryPresentation
{
    private IChatTextGroupView view;

    public RectTransform RectTransform => view != null ? view.RectTransform : transform as RectTransform;

    private readonly List<ChatText> chatTexts =
        new List<ChatText>();

    private const int MaxMessages = 20;
    private const float BaseHeight = 400f;
    private const float LineHeight = 50f;

    private int scrollNum;
    private int scroll;

    private void Awake()
    {
        IChatTextGroupView[] providers = GetComponents<MonoBehaviour>()
            .OfType<IChatTextGroupView>().ToArray();
        if (providers.Length == 1)
            view = providers[0];
        else
            Debug.LogError("[ChatTextGroup] Expected exactly one same-object view provider.", this);
    }

    private void Update()
    {
        if (scroll <= 0)
            return;

        float wheel =
            InputCompat.GetAxis("Mouse ScrollWheel");

        if (wheel > 0f)
            SetScroll(scrollNum + 1);
        else if (wheel < 0f)
            SetScroll(scrollNum - 1);
    }

    public void InputContent(string content)
    {
        CreateChatText(content, Color.white);
    }

    public void InputContent(
        string content,
        Color32 color)
    {
        CreateChatText(content, color);
    }

    private void CreateChatText(
        string content,
        Color color)
    {
        if (view == null || view.ChatTextPrefab == null)
            return;

        ChatText component =
            Instantiate(view.ChatTextPrefab)
                .GetComponent<ChatText>();

        if (component == null)
        {
            Destroy(component != null
                ? component.gameObject
                : null);

            return;
        }

        component.transform.SetParent(
            transform,
            false
        );

        component.GetContent(content, color);

        chatTexts.Add(component);

        TrimMessages();
        UpdateLayout();
    }

    private void TrimMessages()
    {
        while (chatTexts.Count > MaxMessages)
        {
            ChatText oldest = chatTexts[0];

            chatTexts.RemoveAt(0);

            if (oldest != null)
                Destroy(oldest.gameObject);
        }
    }

    private void UpdateLayout()
    {
        if (RectTransform == null)
            return;

        Canvas.ForceUpdateCanvases();

        float totalHeight = 0f;

        for (int i = 0; i < chatTexts.Count; i++)
        {
            ChatText chat = chatTexts[i];

            if (chat == null ||
                chat.rectTransform == null)
            {
                continue;
            }

            totalHeight +=
                Mathf.Max(
                    LineHeight,
                    chat.rectTransform.rect.height
                );
        }

        RectTransform.SetSizeWithCurrentAnchors(
            UnityEngine.RectTransform.Axis.Vertical,
            Mathf.Max(
                BaseHeight,
                totalHeight
            )
        );

        scroll = Mathf.Max(
            0,
            Mathf.CeilToInt(
                (totalHeight - BaseHeight) /
                LineHeight
            )
        );

        if (scrollNum > scroll)
            scrollNum = scroll;

        ApplyScrollPosition();
    }

    private void SetScroll(int value)
    {
        scrollNum =
            Mathf.Clamp(
                value,
                0,
                scroll
            );

        ApplyScrollPosition();
    }

    private void ApplyScrollPosition()
    {
        if (RectTransform == null)
            return;

        Vector3 position =
        RectTransform.localPosition;

        position.y =
            -225f -
            LineHeight * scrollNum;

        RectTransform.localPosition = position;
    }

    public void Clear()
    {
        for (int i = 0; i < chatTexts.Count; i++)
        {
            if (chatTexts[i] != null)
                Destroy(chatTexts[i].gameObject);
        }

        chatTexts.Clear();

        scroll = 0;
        scrollNum = 0;

        if (RectTransform != null)
        {
            RectTransform.SetSizeWithCurrentAnchors(
                UnityEngine.RectTransform.Axis.Vertical,
                BaseHeight
            );

            Vector3 position =
                RectTransform.localPosition;

            position.y = -225f;

            RectTransform.localPosition =
                position;
        }
    }
}
