using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;

public class PortalController : MonoBehaviour
{
	public int OnlineId;

	private List<Portal> portals = new List<Portal>();

	public bool HasPortals => portals != null && portals.Count > 0;

	private GameObject GetPortalPrefab(int type)
	{
		if (GameManager.Instance == null || GameManager.Instance.GameConf == null)
			return null;

		return type switch
		{
			1 => GameManager.Instance.GameConf.CirclePortal,
			2 => GameManager.Instance.GameConf.RhombusPortal,
			_ => GameManager.Instance.GameConf.SquarePortal
		};
	}

	private List<Grid> GetAvailablePortalGrids()
	{
		List<Grid> candidates = new List<Grid>();
		if (MapManager.Instance == null || MapManager.Instance.mapList == null)
			return candidates;

		for (int i = 0; i < MapManager.Instance.mapList.Count; i++)
		{
			MapBase map = MapManager.Instance.mapList[i];
			if (map == null || map.GridList == null)
				continue;

			for (int j = 0; j < map.GridList.Count; j++)
			{
				Grid grid = map.GridList[j];
				if (grid != null && grid.Point.x >= 3 && !grid.isWaterGrid)
					candidates.Add(grid);
			}
		}

		return candidates;
	}

	public void InitThis(int portalNum, int type)
	{
		GameObject prefab = GetPortalPrefab(type);
		if (prefab == null || MapManager.Instance == null)
		{
			Debug.LogError("[PortalController] Cannot initialize portals without a valid prefab and map manager.");
			return;
		}

		portalNum = Mathf.Clamp(portalNum, 2, 5);
		List<Grid> candidates = GetAvailablePortalGrids();
		int createCount = Mathf.Min(portalNum, candidates.Count);
		if (createCount < portalNum)
		{
			Debug.LogWarning(
				"[PortalController] Requested " + portalNum +
				" portals, but only " + createCount +
				" unique non-water grids are available."
			);
		}

		for (int i = 0; i < createCount; i++)
		{
			int gridIndex = Random.Range(0, candidates.Count);
			Grid grid = candidates[gridIndex];
			candidates.RemoveAt(gridIndex);

			GameObject portalObject = Object.Instantiate(prefab);
			Portal portal = portalObject != null
				? portalObject.GetComponent<Portal>()
				: null;
			if (portal == null)
			{
				if (portalObject != null)
					Object.Destroy(portalObject);
				Debug.LogError("[PortalController] Portal prefab is missing the Portal component.");
				continue;
			}

			portal.InitThis(grid, this);
			portal.transform.SetParent(base.transform);
			portals.Add(portal);
		}

		if (portals.Count == 0)
			return;

		if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
		{
			List<Vector2> positions = new List<Vector2>();
			for (int i = 0; i < portals.Count; i++)
			{
				if (portals[i] != null && portals[i].CurrGrid != null)
					positions.Add(portals[i].CurrGrid.Position);
			}

			OnlineId = OnlineNetworkServer.Instance.ItemId;
			PortalSpawn spawn = new PortalSpawn
			{
				OnlineId = OnlineId,
				Pos = positions,
				type = type
			};
			OnlineNetworkServer.Instance.SpawnPortal(spawn);
		}

		StartCoroutine(ResetDoor());
	}

	public void ClientInit(PortalSpawn spawn)
	{
		if (spawn == null || spawn.Pos == null ||
			GameManager.Instance == null ||
			MapManager.Instance == null)
		{
			Debug.LogWarning("[PortalController] Ignored an incomplete portal spawn packet.");
			return;
		}

		GameObject prefab = GetPortalPrefab(spawn.type);
		if (prefab == null)
			return;

		OnlineId = spawn.OnlineId;
		for (int i = 0; i < spawn.Pos.Count; i++)
		{
			Grid grid = MapManager.Instance.GetGridByWorldPos(spawn.Pos[i]);
			if (grid == null)
				continue;

			GameObject portalObject = Object.Instantiate(prefab);
			Portal portal = portalObject != null
				? portalObject.GetComponent<Portal>()
				: null;
			if (portal == null)
			{
				if (portalObject != null)
					Object.Destroy(portalObject);
				Debug.LogError("[PortalController] Client portal prefab is missing the Portal component.");
				continue;
			}

			portal.InitThis(grid, this);
			portal.transform.SetParent(base.transform);
			portals.Add(portal);
		}
	}


	private IEnumerator ResetDoor()
	{
		while (true)
		{
			yield return new WaitForSeconds(60f);
			ResetAllPortal();
		}
	}

	private void ResetAllPortal()
	{
		if (portals == null || portals.Count == 0 ||
			GameManager.Instance == null || MapManager.Instance == null)
		{
			return;
		}

		List<Grid> candidates = GetAvailablePortalGrids();
		HashSet<Grid> occupied = new HashSet<Grid>();
		for (int i = 0; i < portals.Count; i++)
		{
			if (portals[i] != null && portals[i].CurrGrid != null)
				occupied.Add(portals[i].CurrGrid);
		}

		for (int i = 0; i < portals.Count; i++)
		{
			Portal portal = portals[i];
			if (portal == null || Random.Range(0, 2) > 0)
				continue;

			occupied.Remove(portal.CurrGrid);
			List<Grid> available = new List<Grid>();
			for (int j = 0; j < candidates.Count; j++)
			{
				if (candidates[j] != null && !occupied.Contains(candidates[j]))
					available.Add(candidates[j]);
			}

			if (available.Count == 0)
			{
				if (portal.CurrGrid != null)
					occupied.Add(portal.CurrGrid);
				continue;
			}

			Grid nextGrid = available[Random.Range(0, available.Count)];
			portal.ResetThis(nextGrid);
			occupied.Add(nextGrid);

			if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Portal;
				synItem.SynCode[0] = i;
				synItem.Twofloat = nextGrid.Position;
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}
	}

	public void ClientReset(SynItem syn)
	{
		if (syn == null || portals == null ||
			syn.SynCode[0] < 0 || syn.SynCode[0] >= portals.Count ||
			portals[syn.SynCode[0]] == null ||
			MapManager.Instance == null)
		{
			return;
		}

		Grid grid = MapManager.Instance.GetGridByWorldPos(syn.Twofloat);
		if (grid != null)
			portals[syn.SynCode[0]].ResetThis(grid);
	}

	public Portal GetNextPortal(Portal portal)
	{
		if (portals == null || portals.Count < 2 || portal == null)
			return null;

		int index = portals.IndexOf(portal);
		if (index < 0)
			return null;

		for (int offset = 1; offset < portals.Count; offset++)
		{
			Portal next = portals[(index + offset) % portals.Count];
			if (next != null && next.CurrGrid != null)
				return next;
		}

		return null;
	}
}
