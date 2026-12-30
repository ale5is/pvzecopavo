using UnityEngine;

namespace SocketSave
{
	// Retained as a legacy DTO for wire-format auditing/compatibility only.
	// Current clients do not emit client-authoritative slot-machine results.
	[System.Serializable]
	public class SlotMchBag
	{
		public int num;

		public Vector2 mapPos;

		public SlotMachineCard card = new SlotMachineCard();
	}
}
