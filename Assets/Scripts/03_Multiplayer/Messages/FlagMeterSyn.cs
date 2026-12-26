using System.Collections.Generic;

namespace SocketSave
{
	[System.Serializable]
	public class FlagMeterSyn
	{
		public int Type;

		public string SpTxt;

		public float FillA;

		public List<float> FlagPos;
	}
}
