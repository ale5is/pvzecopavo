using UnityEngine;

public class GridSelector : MonoBehaviour
{
	public Grid grid;

	private SpriteRenderer REnderer;

	private bool isSelected;

	private void Awake()
	{
		REnderer = GetComponent<SpriteRenderer>();
	}

	private void OnMouseDown()
	{
		if (!MyTool.IsPointerOverGameObject() && CreatePanel.Instance != null && grid != null)
		{
			if (isSelected)
			{
				CancelSelect();
			}
			else
			{
				SelectThis();
			}
			CreatePanel.Instance.SelectorMouseDown(this);
		}
	}

	private void OnMouseUp()
	{
		if (CreatePanel.Instance == null)
			return;

		if (MyTool.IsPointerOverGameObject())
			CreatePanel.Instance.CancelSelectorDrag();
		else
			CreatePanel.Instance.SelectorMouseUp();
	}

	public void SelectThis()
	{
		if (grid == null)
			return;

		isSelected = true;
		if (REnderer != null)
			REnderer.color = Color.green;
		if (CreatePanel.Instance != null)
			CreatePanel.Instance.AddGridSelection(this);
	}

	public void CancelSelect()
	{
		isSelected = false;
		if (REnderer != null)
			REnderer.color = Color.white;
		if (CreatePanel.Instance != null)
			CreatePanel.Instance.RemoveGridSelection(this);
	}
}
