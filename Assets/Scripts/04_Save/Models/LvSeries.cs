using System;
using System.Collections.Generic;

namespace SaveClass
{
	[Serializable]
	public class LvSeries
	{
		public List<LvSave> LvSaves = new List<LvSave>();

		public List<LvSave> LvSavesMiniGame = new List<LvSave>();

		public List<LvSave> LvSavesPuzzle = new List<LvSave>();
	}
}
