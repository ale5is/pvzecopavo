using UnityEngine;

public interface IStatsManagerView
{
    GameObject StatsDisPreFab { get; }
    Transform Content { get; }
    GameObject ScrollView { get; }
}
