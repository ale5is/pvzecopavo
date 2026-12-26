using SaveClass;
using UnityEngine;

public interface IStatsManagerView
{
    GameObject StatsDisPreFab { get; }
    Transform Content { get; }
    GameObject ScrollView { get; }
    void ShowStats(StatsAndAcvSave statsSave);
    void HideStats();
}
