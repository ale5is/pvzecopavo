using System.Collections.Generic;
using SaveClass;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class StatsManagerPresentationAdapter : MonoBehaviour, IStatsManagerView
{
    [SerializeField] private GameObject statsDisPreFab;
    [SerializeField] private Transform content;
    [SerializeField] private GameObject scrollView;

    private readonly List<Text> loadedValues = new List<Text>();
    private readonly List<GameObject> loadedRows = new List<GameObject>();

    private static readonly StatsEnum[] StatsList =
    {
        StatsEnum.GameTime,
        StatsEnum.GameOpenNum,
        StatsEnum.EarnMoney,
        StatsEnum.SpendMoney,
        StatsEnum.ClickMoney,
        StatsEnum.WinNum,
        StatsEnum.FailNum,
        StatsEnum.ReStartNum,
        StatsEnum.OverAcvNum,
        StatsEnum.ShovelOffNum,
        StatsEnum.MowerStartNum,
        StatsEnum.VaseBreakNum,
        StatsEnum.ClickSunNum,
        StatsEnum.NutFirstAidNum,
        StatsEnum.AbsorbEquipNum,
        StatsEnum.ChangeMapNum,
        StatsEnum.CheatSquashNum,
        StatsEnum.EatGraveNum,
        StatsEnum.WakeUpNum
    };

    public GameObject StatsDisPreFab => statsDisPreFab;
    public Transform Content => content;
    public GameObject ScrollView => scrollView;

    public void HideStats()
    {
        if (ScrollView != null)
            ScrollView.SetActive(false);
    }

    public void ShowStats(StatsAndAcvSave statsSave)
    {
        if (statsSave == null || statsSave.OtherStats == null || ScrollView == null)
            return;

        ScrollView.SetActive(true);

        ScrollRect scrollRect = ScrollView.GetComponent<ScrollRect>();
        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 0f;

        bool rebuildRows = loadedValues.Count != StatsList.Length ||
            loadedRows.Count != StatsList.Length;
        if (!rebuildRows)
        {
            for (int i = 0; i < StatsList.Length; i++)
            {
                if (loadedValues[i] == null || loadedRows[i] == null)
                {
                    rebuildRows = true;
                    break;
                }
            }
        }

        if (rebuildRows)
        {
            for (int i = 0; i < loadedRows.Count; i++)
            {
                if (loadedRows[i] != null)
                    Destroy(loadedRows[i]);
            }

            loadedRows.Clear();
            loadedValues.Clear();
        }

        if (loadedValues.Count == 0)
        {
            for (int i = 0; i < StatsList.Length; i++)
            {
                if (StatsDisPreFab == null || Content == null)
                    continue;

                GameObject row = Instantiate(StatsDisPreFab);
                if (row == null)
                    continue;

                Transform titleTransform = row.transform.Find("TitleText");
                Transform valueTransform = row.transform.Find("NumText");
                if (titleTransform == null || valueTransform == null)
                {
                    Destroy(row);
                    continue;
                }

                Text titleText = titleTransform.GetComponent<Text>();
                Text valueText = valueTransform.GetComponent<Text>();
                if (titleText == null || valueText == null)
                {
                    Destroy(row);
                    continue;
                }

                titleText.text = GetStatsName(StatsList[i]);
                if (i % 2 == 1)
                {
                    Image image = row.GetComponent<Image>();
                    if (image != null)
                        image.color = new Color(0f, 0f, 0f, 0.1f);
                }

                loadedValues.Add(valueText);
                loadedRows.Add(row);
                row.transform.SetParent(Content, false);
                row.transform.localScale = new Vector3(1.4f, 1.4f);
            }

            RectTransform contentRect = Content != null
                ? Content.GetComponent<RectTransform>()
                : null;
            if (contentRect != null)
                contentRect.sizeDelta = new Vector2(0f, 56f * StatsList.Length);
        }

        int count = Mathf.Min(StatsList.Length, loadedValues.Count);
        for (int i = 0; i < count; i++)
        {
            int index = (int)StatsList[i];
            if (loadedValues[i] == null)
                continue;

            if (index < 0 || index >= statsSave.OtherStats.Count)
            {
                loadedValues[i].text = "0";
                continue;
            }

            loadedValues[i].text = StatsList[i] == StatsEnum.GameTime
                ? FormatGameTime(statsSave.OtherStats[index])
                : statsSave.OtherStats[index].ToString();
        }

        RectTransform finalContentRect = Content != null
            ? Content.GetComponent<RectTransform>()
            : null;
        if (finalContentRect != null)
            finalContentRect.localPosition = new Vector2(0f, 0f);
    }

    private static string FormatGameTime(int totalSeconds)
    {
        int days = totalSeconds / 86400;
        int remainder = totalSeconds % 86400;
        int hours = remainder / 3600;
        int minutes = remainder % 3600 / 60;
        string text = string.Empty;
        if (days > 0)
            text += days + "d";
        if (hours > 0)
            text += hours + "h";
        return text + minutes + "m";
    }

    private static string GetStatsName(StatsEnum stats)
    {
        switch (stats)
        {
            case StatsEnum.GameTime: return "Tiempo de juego";
            case StatsEnum.GameOpenNum: return "Veces que se abrió el juego";
            case StatsEnum.EarnMoney: return "Dinero ganado";
            case StatsEnum.SpendMoney: return "Dinero gastado";
            case StatsEnum.ClickMoney: return "Dinero recogido consecutivamente";
            case StatsEnum.EatGraveNum: return "Lápidas destruidas";
            case StatsEnum.WinNum: return "Niveles ganados";
            case StatsEnum.FailNum: return "Niveles perdidos";
            case StatsEnum.ReStartNum: return "Reinicios";
            case StatsEnum.WakeUpNum: return "Plantas despertadas";
            case StatsEnum.OverAcvNum: return "Logros completados";
            case StatsEnum.CheatSquashNum: return "Calabazas engañadas";
            case StatsEnum.ShovelOffNum: return "Usos de la pala";
            case StatsEnum.MowerStartNum: return "Cortadoras de césped activadas";
            case StatsEnum.VaseBreakNum: return "Jarrones destruidos";
            case StatsEnum.ClickSunNum: return "Soles recogidos";
            case StatsEnum.NutFirstAidNum: return "Usos de reparación de nueces";
            case StatsEnum.AbsorbEquipNum: return "Equipamientos atraídos";
            case StatsEnum.ChangeMapNum: return "Cambios de mapa";
            default: return "???";
        }
    }
}
