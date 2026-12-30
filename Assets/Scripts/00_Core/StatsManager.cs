using System.Linq;
using SaveClass;
using UnityEngine;

public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance;

    private IStatsManagerView view;

    private IStatsManagerView View => view != null ? view : ResolveView();

    private StatsAndAcvSave StatsSave
    {
        get
        {
            return GameManager.Instance != null ? GameManager.Instance.StatsAcvSave : null;
        }
    }

    private void Awake()
    {
        Instance = this;
        ResolveView();
    }

    private IStatsManagerView ResolveView()
    {
        IStatsManagerView[] providers = GetComponents<MonoBehaviour>()
            .OfType<IStatsManagerView>().ToArray();
        if (providers.Length == 1)
            view = providers[0];
        else
            Debug.LogError("[StatsManager] Expected exactly one same-object view provider.", this);
        return view;
    }

    private void Start()
    {
        View?.HideStats();
    }

    private void EnsureStatsCapacity()
    {
        StatsRecorder.EnsureStatsCapacity();
    }

    public void LoadStatsSave()
    {
        EnsureStatsCapacity();
    }

    public void AddStatsNum(StatsEnum stats, int addNum = 1)
    {
        StatsRecorder.AddStatsNum(stats, addNum);
    }

    public void ClearStatsNum(StatsEnum stats)
    {
        StatsRecorder.ClearStatsNum(stats);
    }

    public void LoadStats()
    {
        EnsureStatsCapacity();
        if (StatsSave == null || StatsSave.OtherStats == null)
            return;

        View?.ShowStats(StatsSave);
    }

    public void CloseViwer()
    {
        View?.HideStats();
    }
}
