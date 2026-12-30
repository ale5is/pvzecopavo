using UnityEngine;

[DisallowMultipleComponent]
public sealed class CustomContentPanelsAdapter : MonoBehaviour, ICustomContentPanels
{
    private CustomMapPanel mapPanel;
    private CustomLevelPanel levelPanel;

    public CustomMapPanel MapPanel
    {
        get
        {
            if (mapPanel == null)
                TryResolvePanels();
            return mapPanel;
        }
    }

    public CustomLevelPanel LevelPanel
    {
        get
        {
            if (levelPanel == null)
                TryResolvePanels();
            return levelPanel;
        }
    }

    private void Awake()
    {
        if (TryResolvePanels())
            CustomContentPanelRegistry.Register(this);
    }

    private void OnDestroy()
    {
        CustomContentPanelRegistry.Unregister(this);
    }

    private bool TryResolvePanels()
    {
        CustomMapPanel[] mapPanels = GetComponentsInChildren<CustomMapPanel>(true);
        CustomLevelPanel[] levelPanels = GetComponentsInChildren<CustomLevelPanel>(true);
        if (mapPanels.Length != 1 || levelPanels.Length != 1)
        {
            Debug.LogError(
                "[CustomContentPanelsAdapter] Expected exactly one CustomMapPanel and one CustomLevelPanel under Canvas.",
                this);
            mapPanel = null;
            levelPanel = null;
            return false;
        }

        mapPanel = mapPanels[0];
        levelPanel = levelPanels[0];
        return true;
    }
}
