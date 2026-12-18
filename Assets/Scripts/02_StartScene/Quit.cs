using UnityEngine;

namespace StartScene
{
	public class Quit : MonoBehaviour
	{
		public Sprite EnterGreen;

		private Sprite ExitSprite;

		public SpriteRenderer spriteRenderer;

		private void Start()
		{
			if (spriteRenderer != null)
			ExitSprite = spriteRenderer.sprite;
		}

		private void OnMouseEnter()
		{
			if (!MyTool.IsPointerOverGameObject())
			{
				if (spriteRenderer != null && EnterGreen != null)
					spriteRenderer.sprite = EnterGreen;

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
			if (spriteRenderer != null)
				spriteRenderer.sprite = ExitSprite;
		}

		private void OnMouseDown()
		{
			if (!MyTool.IsPointerOverGameObject())
			{
				if (AudioManager.Instance != null &&
					GameManager.Instance != null &&
					GameManager.Instance.AudioConf != null)
				{
					AudioClip clip = Random.Range(0, 2) == 1
						? GameManager.Instance.AudioConf.Tap
						: GameManager.Instance.AudioConf.Tap2;
					if (clip != null)
						AudioManager.Instance.PlayEFAudio(
							clip,
						base.transform.position,
						isAll: true
						);
				}

				if (UIManager.Instance != null &&
					UIManager.Instance.ConfirmPanelPresentation != null)
				{
					UIManager.Instance.ConfirmPanelPresentation.InitEvent(() =>
					{
						Application.Quit();
					}, "确定退出游戏？", "你即将退出游戏。", "");
				}
			}
		}
	}
}
