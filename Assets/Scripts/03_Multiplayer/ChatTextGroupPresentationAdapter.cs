using UnityEngine;

[DisallowMultipleComponent]
public sealed class ChatTextGroupPresentationAdapter : MonoBehaviour, IChatTextGroupView
{
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private GameObject chatTextPrefab;

    public RectTransform RectTransform => rectTransform != null ? rectTransform : transform as RectTransform;
    public GameObject ChatTextPrefab => chatTextPrefab;
}
