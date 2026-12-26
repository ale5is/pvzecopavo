using UnityEngine;

/// <summary>Map series/type labels and GameConf prefab associations.</summary>
public static class MapCatalog
{
	public static string GetSeriesName(MapSeries type)
	{
		string result = "";
		switch (type)
		{
		case MapSeries.Yard:
			result = "庭院";
			break;
		case MapSeries.Swamp:
			result = "沼泽";
			break;
		case MapSeries.CustomYard:
			result = "自定义庭院";
			break;
		}
		return result;
	}

	public static string GetTypeName(MapType type)
	{
		string result = "";
		switch (type)
		{
		case MapType.FrontYard:
			result = "前院";
			break;
		case MapType.BackYard:
			result = "后院";
			break;
		case MapType.Roof:
			result = "屋顶";
			break;
		case MapType.FrontSwamp:
			result = "沼泽前院";
			break;
		case MapType.BackSwamp:
			result = "沼泽后院";
			break;
		case MapType.Basement:
			result = "沼泽地下";
			break;
		case MapType.PvPYard:
			result = "对战前院";
			break;
		case MapType.CustomYard:
			result = "自定义庭院";
			break;
		}
		return result;
	}

	public static GameObject GetPrefab(GameConf config, MapType type)
	{
		if (config == null)
			return null;
		GameObject result = null;
		switch (type)
		{
		case MapType.FrontYard:
			result = config.FrontYard;
			break;
		case MapType.BackYard:
			result = config.BackYard;
			break;
		case MapType.Roof:
			result = config.Roof;
			break;
		case MapType.FrontSwamp:
			result = config.FrontSwamp;
			break;
		case MapType.BackSwamp:
			result = config.BackSwamp;
			break;
		case MapType.Basement:
			result = config.BackSwamp;
			break;
		case MapType.PvPYard:
			result = config.PvPYard;
			break;
		case MapType.CustomYard:
			result = config.CustomYard;
			break;
		}
		return result;
	}

}
