using System.Collections.Generic;
using UnityEngine;

public class Obstacle : MonoBehaviour
{
	public MapBase CurrMap;

	protected List<int> InLines = new List<int>();

	protected Coroutine BrightCoroutine;

	protected Collider2D collider2d;

	private void Awake()
	{
		collider2d = GetComponent<Collider2D>();
		if (collider2d != null)
			collider2d.enabled = false;
		else
			Debug.LogWarning("[Obstacle] Missing Collider2D component.");
	}

	private void Start()
	{
		if (MapManager.Instance != null)
			MapManager.Instance.AddObstacle(this);
	}

	private void OnDestroy()
	{
		if (MapManager.Instance != null)
			MapManager.Instance.RemoveObstacle(this);
	}

	public bool ContainLine(int line)
	{
		return InLines != null && InLines.Contains(line);
	}

	public virtual void HurtThis(float hurt)
	{
	}

	public void DestroyThis()
	{
		if (MapManager.Instance != null)
			MapManager.Instance.RemoveObstacle(this);
		Object.Destroy(base.gameObject);
	}
}
