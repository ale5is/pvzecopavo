using UnityEngine;

namespace StartScene
{
	public class Almanac : MonoBehaviour
	{
		public Renderer REnderer;
		private bool isOpening;

		private void OnMouseEnter()
		{
			if (MyTool.IsPointerOverGameObject())
				return;

			if (REnderer != null)
				REnderer.material.SetFloat("_Brightness", 1.3f);

			if (AudioManager.Instance != null &&
				GameManager.Instance != null &&
				GameManager.Instance.AudioConf != null &&
				GameManager.Instance.AudioConf.Bleep != null)
			{
				AudioManager.Instance.PlayEFAudio(
					GameManager.Instance.AudioConf.Bleep,
					transform.position,
					isAll: true
				);
			}
		}

		private void OnMouseExit()
		{
			if (REnderer != null)
				REnderer.material.SetFloat("_Brightness", 1f);
		}

		private void OnMouseDown()
		{
			if (MyTool.IsPointerOverGameObject())
				return;
			if (isOpening || AlmanacScence.Instance != null)
				return;

			if (AudioManager.Instance != null &&
				GameManager.Instance != null &&
				GameManager.Instance.AudioConf != null)
			{
				AudioClip clip = Random.Range(0, 2) == 1
					? GameManager.Instance.AudioConf.Tap
					: GameManager.Instance.AudioConf.Tap2;
				if (clip != null)
					AudioManager.Instance.PlayEFAudio(clip, transform.position, isAll: true);
			}

			isOpening = true;
			FrontendCatalogSceneBootstrap.EnsureOptionalSceneLoaded(
				FrontendCatalogSceneBootstrap.AlmanacSceneName,
				() =>
				{
					isOpening = false;
					if (AlmanacScence.Instance != null)
						AlmanacScence.Instance.InitAlmanac();
					if (CameraControl.Instance != null)
						CameraControl.Instance.SetPosition(new Vector2(-25f, -50f));
				},
				error =>
				{
					isOpening = false;
					Debug.LogError("[Almanac] Could not open almanac: " + error);
				});
		}
	}
}
