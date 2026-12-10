using UnityEngine;

namespace StartScene
{
	public class MapStoneBase : MonoBehaviour
	{
		public Sprite MapSprite;

		public Sprite LightSprite;

		public Sprite normalSprite;

		public int AdventureLvNum;

		public int MiniGameLvNum;

		public int PuzzleLvNum;

		private void OnMouseEnter()
		{
			if (!MyTool.IsPointerOverGameObject() &&
				SelectMap.Instance != null &&
				SelectMap.Instance.SelectedStone != this)
			{
				SpriteRenderer renderer = GetComponent<SpriteRenderer>();
				if (renderer != null && LightSprite != null)
					renderer.sprite = LightSprite;

				if (AudioManager.Instance != null &&
					GameManager.Instance != null &&
					GameManager.Instance.AudioConf != null)
				{
					AudioManager.Instance.PlayEFAudio(
						GameManager.Instance.AudioConf.Bleep,
						base.transform.position,
						isAll: true
					);
				}
			}
		}

		private void OnMouseExit()
		{
			if (SelectMap.Instance == null ||
				SelectMap.Instance.SelectedStone != this)
			{
				SpriteRenderer renderer = GetComponent<SpriteRenderer>();
				if (renderer != null && normalSprite != null)
					renderer.sprite = normalSprite;
			}
		}

		private void OnMouseDown()
		{
			if (!MyTool.IsPointerOverGameObject() &&
				SelectMap.Instance != null &&
				SelectMap.Instance.SelectedStone != this)
			{
				SelectThis();
			}
		}

		public void SelectThis()
		{
			if (SelectMap.Instance == null)
				return;

			SpriteRenderer renderer = GetComponent<SpriteRenderer>();
			if (renderer != null && LightSprite != null)
				renderer.sprite = LightSprite;

			SelectMap.Instance.SelectStone(this);
		}

		public void ClearSelect()
		{
			if (SelectMap.Instance == null ||
				SelectMap.Instance.SelectedStone != this)
			{
				SpriteRenderer renderer = GetComponent<SpriteRenderer>();
				if (renderer != null && normalSprite != null)
					renderer.sprite = normalSprite;
			}
		}
	}
}
