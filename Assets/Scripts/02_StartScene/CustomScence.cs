using UnityEngine;

public class CustomScence : MonoBehaviour
{
	public static CustomScence Instance;

	public GameObject Plantern;

	public Transform Selector;

	public CustomMapPanel mapPanel;

	public CustomLevelPanel levelPanel;

	private void Awake()
	{
		Instance = this;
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
