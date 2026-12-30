using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class AcvmentManagerPresentationAdapter : MonoBehaviour, IAcvmentManagerView
{
    [SerializeField] private GameObject achivPrefab;
    [SerializeField] private Sprite emptyIcon;
    [SerializeField] private List<Sprite> acvIcons = new List<Sprite>();

    private readonly List<TextMesh> loadedCounts = new List<TextMesh>();
    private readonly List<SpriteRenderer> loadedIcons = new List<SpriteRenderer>();
    private readonly List<GameObject> loadedRows = new List<GameObject>();

    public void ShowAchievements(IReadOnlyList<int> savedCounts)
    {
        if (achivPrefab == null || savedCounts == null)
            return;

        int total = AchievementCatalog.DisplayOrder.Count;
        bool rebuild = loadedCounts.Count != total || loadedIcons.Count != total || loadedRows.Count != total;
        if (!rebuild)
        {
            for (int i = 0; i < total; i++)
            {
                if (loadedCounts[i] == null || loadedIcons[i] == null || loadedRows[i] == null)
                {
                    rebuild = true;
                    break;
                }
            }
        }

        if (rebuild)
        {
            for (int i = 0; i < loadedRows.Count; i++)
                if (loadedRows[i] != null)
                    Destroy(loadedRows[i]);
            loadedRows.Clear();
            loadedIcons.Clear();
            loadedCounts.Clear();
            CreateRows();
        }

        UpdateRows(savedCounts);
    }

    private void CreateRows()
    {
        for (int i = 0; i < AchievementCatalog.DisplayOrder.Count; i++)
        {
            GameObject row = Instantiate(achivPrefab, transform);
            if (row == null)
                continue;

            Transform iconTransform = row.transform.Find("AcvIcons");
            Transform titleTransform = row.transform.Find("AcvTitle");
            Transform contentTransform = row.transform.Find("AcvContent");
            Transform countTransform = row.transform.Find("AcvOverNum");
            if (iconTransform == null || titleTransform == null || contentTransform == null || countTransform == null)
            {
                Destroy(row);
                continue;
            }

            SpriteRenderer icon = iconTransform.GetComponent<SpriteRenderer>();
            TextMesh title = titleTransform.GetComponent<TextMesh>();
            TextMesh description = contentTransform.GetComponent<TextMesh>();
            TextMesh count = countTransform.GetComponent<TextMesh>();
            if (icon == null || title == null || description == null || count == null)
            {
                Destroy(row);
                continue;
            }

            row.transform.localPosition = new Vector3(0f, -2.5f - 1.5f * i);
            Acvname achievement = AchievementCatalog.DisplayOrder[i];
            title.text = AchievementCatalog.GetName(achievement);
            description.text = AchievementCatalog.GetDescription(achievement);
            count.text = string.Empty;
            icon.color = new Color(1f, 1f, 1f, 0.4f);
            icon.sprite = acvIcons != null && i < acvIcons.Count && acvIcons[i] != null
                ? acvIcons[i]
                : emptyIcon;

            loadedIcons.Add(icon);
            loadedCounts.Add(count);
            loadedRows.Add(row);
        }
    }

    private void UpdateRows(IReadOnlyList<int> savedCounts)
    {
        int total = Mathf.Min(AchievementCatalog.DisplayOrder.Count, loadedIcons.Count);
        for (int i = 0; i < total; i++)
        {
            int index = (int)AchievementCatalog.DisplayOrder[i];
            int value = index >= 0 && index < savedCounts.Count ? savedCounts[index] : 0;
            if (loadedIcons[i] == null || loadedCounts[i] == null)
                continue;

            loadedIcons[i].color = value > 0 ? Color.white : new Color(1f, 1f, 1f, 0.4f);
            loadedCounts[i].text = value > 1 ? value.ToString() : string.Empty;
        }
    }
}
