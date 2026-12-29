using UnityEngine;

namespace StartScene
{
	public class StoreButton : MonoBehaviour
	{
		public int BtnType;

		public Renderer REnderer;

		private void OnMouseEnter()
		{
			if (!MyTool.IsPointerOverGameObject() && REnderer != null)
				REnderer.material.SetFloat("_Brightness", 1.3f);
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

			switch (BtnType)
			{
				case 1:
					if (CameraControl.Instance != null)
						CameraControl.Instance.SetPosition(new Vector2(0f, -30f));
					if (StartSceneManager.Instance != null)
						StartSceneManager.Instance.LoadStartScence(PlayAnim: true);
					if (StoreScence.Instance != null)
					{
						StoreScence.Instance.Close();
					}
					FrontendCatalogSceneBootstrap.UnloadOptionalScene(
						FrontendCatalogSceneBootstrap.StoreSceneName);
					break;
				case 2:
					if (StoreScence.Instance != null)
						StoreScence.Instance.PrevPage();
					break;
				case 3:
					if (StoreScence.Instance != null)
						StoreScence.Instance.NextPage();
					break;
			}
		}
	}
}
