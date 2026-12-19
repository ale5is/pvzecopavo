using UnityEngine;

[DisallowMultipleComponent]
public sealed class StatsManagerPresentationAdapter : MonoBehaviour, IStatsManagerView
{
    [SerializeField] private GameObject statsDisPreFab;
    [SerializeField] private Transform content;
    [SerializeField] private GameObject scrollView;

    public GameObject StatsDisPreFab => statsDisPreFab;
    public Transform Content => content;
    public GameObject ScrollView => scrollView;
}
