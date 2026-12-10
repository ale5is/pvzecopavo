using System.Collections;
using UnityEngine;

namespace StartScene
{
	public class Adventure : MonoBehaviour
	{
		public SpriteRenderer REnderer;

		private bool isSparkle;

		private bool isToDark;

		private void OnMouseEnter()
		{
			if (MyTool.IsPointerOverGameObject())
				return;

			if (REnderer != null && REnderer.sharedMaterial != null)
				REnderer.material.SetFloat("_Brightness", 1.3f);

			if (AudioManager.Instance != null &&
				GameManager.Instance != null &&
				GameManager.Instance.AudioConf != null &&
				GameManager.Instance.AudioConf.Bleep != null)
			{
				AudioManager.Instance.PlayEFAudio(
					GameManager.Instance.AudioConf.Bleep,
					base.transform.position,
					isAll: true
				);
			}
		}

		private void OnMouseExit()
		{
			if (REnderer != null && REnderer.sharedMaterial != null)
				REnderer.material.SetFloat("_Brightness", 1f);
		}

		private void OnMouseDown()
		{
			if (MyTool.IsPointerOverGameObject() ||
				GameManager.Instance == null ||
				GameManager.Instance.isClient ||
				UIManager.Instance == null ||
				AdventureHand.Instance == null ||
				isSparkle)
			{
				return;
			}

			UIManager.Instance.OpenAndFocusUI(isBlack: false);
			base.gameObject.SetActive(true);
			isToDark = true;
			isSparkle = true;
			StartCoroutine(PlayZombieHand());

			if (AudioManager.Instance != null)
			{
				if (GameManager.Instance.AudioConf != null &&
					GameManager.Instance.AudioConf.GraveButton != null)
				{
					AudioManager.Instance.PlayEFAudio(
						GameManager.Instance.AudioConf.GraveButton,
						base.transform.position,
						isAll: true
					);
				}

				AudioManager.Instance.StopBgAudio();
			}
		}

		private void Update()
		{
			if (!isSparkle || REnderer == null)
			{
				return;
			}
			float r = REnderer.color.r;
			if (isToDark)
			{
				if (r > 0.6f)
				{
					r -= Time.deltaTime * 4f;
					REnderer.color = new Color(r, r, r, 1f);
				}
				else
				{
					isToDark = false;
				}
			}
			else if (r < 1f)
			{
				r += Time.deltaTime * 4f;
				REnderer.color = new Color(r, r, r, 1f);
			}
			else
			{
				isToDark = true;
			}
		}

		private IEnumerator PlayZombieHand()
		{
			if (AdventureHand.Instance != null)
				AdventureHand.Instance.StartPlay();

			if (AudioManager.Instance != null &&
				GameManager.Instance != null &&
				GameManager.Instance.AudioConf != null)
			{
				if (GameManager.Instance.AudioConf.DirtRise != null)
					AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.DirtRise, base.transform.position, isAll: true);
				if (GameManager.Instance.AudioConf.GameOver != null)
					AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.GameOver, base.transform.position, isAll: true);
			}

			yield return new WaitForSeconds(1.2f);

			if (AudioManager.Instance != null &&
				GameManager.Instance != null &&
				GameManager.Instance.AudioConf != null &&
				GameManager.Instance.AudioConf.EvilLaugh != null)
			{
				AudioManager.Instance.PlayEFAudio(
					GameManager.Instance.AudioConf.EvilLaugh,
					base.transform.position,
					isAll: true
				);
			}

			yield return new WaitForSeconds(2.6f);

			if (LevelSelector.Instance != null)
				LevelSelector.Instance.StartAdvcGame();
			else
				Debug.LogWarning("[Adventure] LevelSelector is unavailable after the adventure intro.");

			isSparkle = false;
			if (AdventureHand.Instance != null)
				AdventureHand.Instance.transform.localScale = Vector3.zero;
			if (UIManager.Instance != null)
				UIManager.Instance.CloseUI();
			if (REnderer != null)
				REnderer.color = Color.white;
		}
	}
}
