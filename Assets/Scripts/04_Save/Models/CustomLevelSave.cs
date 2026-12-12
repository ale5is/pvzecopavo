using System;
using System.Collections.Generic;

namespace SaveClass
{
	[Serializable]
	public class CustomLevelSave
	{
		[NonSerialized]
		public string SavePath;

		public string LvName;

		public string LvBrief;

		public LVType lVType;

		public MapSeries series;

		public List<MapType> mapTypes;

		// File names (not absolute paths) of custom maps selected for each map slot.
		// Empty entries preserve alignment with mapTypes for built-in maps.
		public List<string> customMapFiles;
	}
}
