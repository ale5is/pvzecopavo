using UnityEngine;

public class CustomScence : MonoBehaviour
{
	public static CustomScence Instance;

	public GameObject Plantern;

	public Transform Selector;

    public CustomMapPanel mapPanel => CustomContentPanelRegistry.Current != null
        ? CustomContentPanelRegistry.Current.MapPanel
        : null;

    public CustomLevelPanel levelPanel => CustomContentPanelRegistry.Current != null
        ? CustomContentPanelRegistry.Current.LevelPanel
        : null;

	private void Awake()
	{
		Instance = this;
	}

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

	private void Start()
	{
		if (Plantern != null)
			Plantern.SetActive(false);
	}

	public void OpenInit()
	{
		if (Plantern != null)
			Plantern.SetActive(true);
	}

	public void Close()
	{
		if (Plantern != null)
			Plantern.SetActive(false);
	}

	public void SetSelectorPos(Vector2 pos)
	{
		if (Selector != null)
			Selector.position = pos;
	}

	public void OpenCustomMap()
	{
		if (mapPanel != null)
			mapPanel.OpenInit();
	}

	public void OpenCustomLevel()
	{
		if (levelPanel != null)
			levelPanel.OpenInit();
	}
}
