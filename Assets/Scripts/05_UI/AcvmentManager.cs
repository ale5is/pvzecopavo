using SaveClass;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class AcvmentManager : MonoBehaviour
{
    public static AcvmentManager Instance;

    private readonly AchievementProgressService progress = new AchievementProgressService();

    private IAcvmentManagerView view;
    private IAcvmentManagerView View => view != null ? view : ResolveView();

    private List<int> OverAcvmentNum
    {
        get
        {
            if (GameManager.Instance == null)
                return null;

            if (GameManager.Instance.StatsAcvSave == null)
                GameManager.Instance.StatsAcvSave =
                    new StatsAndAcvSave();

            if (GameManager.Instance.StatsAcvSave.OverAcvNum == null)
                GameManager.Instance.StatsAcvSave.OverAcvNum =
                    new List<int>();

            return GameManager.Instance.StatsAcvSave.OverAcvNum;
        }
    }

    private void Awake()
    {
        Instance = this;
        ResolveView();
    }

    private IAcvmentManagerView ResolveView()
    {
        IAcvmentManagerView[] providers = GetComponents<MonoBehaviour>()
            .OfType<IAcvmentManagerView>().ToArray();
        if (providers.Length == 1)
            view = providers[0];
        else
            Debug.LogError("[AcvmentManager] Expected exactly one same-object presentation provider.", this);
        return view;
    }

    public void LoadAcvSave()
    {
        List<int> save = OverAcvmentNum;

        if (save == null)
            return;

        progress.EnsureCapacity(save);
    }

    public void LVResetThis()
    {
        progress.ResetLevel();
    }

    public void GetAchievement(
        Acvname achiv,
        string playerName)
    {
        if (GameManager.Instance == null)
            return;

        if (GameManager.Instance.LocalPlayerSave != null &&
            playerName ==
            GameManager.Instance.LocalPlayerSave.playerName)
        {
            GetAchievement(achiv);
            return;
        }

        if (GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.SendAcvmentGet(
                achiv,
                playerName
            );
        }
    }

    public void GetAchievement(Acvname achiv)
    {
        if (GameManager.Instance == null)
            return;

        List<int> save = OverAcvmentNum;

        if (save == null)
            return;

        AchievementProgressResult result = progress.TryRecord(achiv, save);
        if (!result.Recorded)
            return;

        if (result.FirstCompletion)
        {
            StatsRecorder.AddStatsNum(StatsEnum.OverAcvNum);

            if (ChatInput.Instance != null &&
                GameManager.Instance.LocalPlayerSave != null)
            {
                ChatInput.Instance.SendMessageToAll(
                    "Completó el logro <color=#41FF00>[" +
                    AchievementCatalog.GetName(achiv) +
                    "]</color>!",
                    needName: true
                );
            }

            if (AudioManager.Instance != null &&
                GameManager.Instance.AudioConf != null)
            {
                AudioManager.Instance.PlayEFAudio(
                    GameManager.Instance.AudioConf.Achivment,
                    Vector2.zero,
                    isAll: true
                );
            }
        }

        // Repeatable achievements display a completion count; persist every increment.
        GameManager.Instance.SaveSAInfo();
    }

    public void InitAcvment()
    {
        List<int> savedCounts = OverAcvmentNum;
        if (savedCounts == null)
            return;

        View?.ShowAchievements(savedCounts);
    }
}
