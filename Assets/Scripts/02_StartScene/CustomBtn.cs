using System.Collections;
using UnityEngine;

namespace StartScene
{
    public class CustomBtn : MonoBehaviour
    {
        public int BtnType;
        public Renderer REnderer;
        private bool isOpeningCustomScene;

        private IEnumerator OpenCustomSceneAfterLoad()
        {
            // CustomScence.Start hides Plantern; wait one frame before opening it.
            yield return null;
            if (CustomScence.Instance != null)
            {
                CustomScence.Instance.OpenInit();
                if (CameraControl.Instance != null)
                    CameraControl.Instance.SetPosition(new Vector2(-25f, -80f));
            }
            else
            {
                Debug.LogError("[CustomBtn] CustomScence controller was not initialized after the scene loaded.");
            }
            isOpeningCustomScene = false;
        }

        private bool CanInteract()
        {
            return GameManager.Instance != null &&
                !GameManager.Instance.isOnline &&
                !MyTool.IsPointerOverGameObject();
        }

        private void PlayAudio(AudioClip clip)
        {
            if (clip != null && AudioManager.Instance != null)
                AudioManager.Instance.PlayEFAudio(clip, transform.position, isAll: true);
        }

        private void OnMouseEnter()
        {
            if (!CanInteract())
                return;

            if (REnderer != null && REnderer.sharedMaterial != null)
                REnderer.material.SetFloat("_Brightness", 1.3f);

            if (GameManager.Instance.AudioConf != null)
                PlayAudio(GameManager.Instance.AudioConf.Bleep);

            if ((BtnType == 3 || BtnType == 4) &&
                CustomScence.Instance != null)
            {
                CustomScence.Instance.SetSelectorPos(transform.position);
            }
        }

        private void OnMouseExit()
        {
            if (REnderer != null && REnderer.sharedMaterial != null)
                REnderer.material.SetFloat("_Brightness", 1f);
        }

        private void OnMouseDown()
        {
            if (!CanInteract())
                return;

            if (GameManager.Instance.AudioConf != null)
            {
                AudioConf audio = GameManager.Instance.AudioConf;
                PlayAudio(Random.Range(0, 2) == 1 ? audio.Tap : audio.Tap2);
            }

            switch (BtnType)
            {
                case 1:
                    if (isOpeningCustomScene || CustomScence.Instance != null)
                        break;

                    isOpeningCustomScene = true;
                    FrontendCatalogSceneBootstrap.EnsureOptionalSceneLoaded(
                        FrontendCatalogSceneBootstrap.CustomSceneName,
                        () => StartCoroutine(OpenCustomSceneAfterLoad()),
                        error =>
                        {
                            isOpeningCustomScene = false;
                            Debug.LogError("[CustomBtn] Could not open custom content: " + error);
                        });
                    break;

                case 2:
                    if (CustomScence.Instance != null)
                        CustomScence.Instance.Close();
                    if (StartSceneManager.Instance != null)
                        StartSceneManager.Instance.LoadStartScence(PlayAnim: true);
                    if (CameraControl.Instance != null)
                        CameraControl.Instance.SetPosition(new Vector2(0f, -30f));
                    FrontendCatalogSceneBootstrap.UnloadOptionalScene(
                        FrontendCatalogSceneBootstrap.CustomSceneName);
                    break;

                case 3:
                    if (CustomScence.Instance != null)
                        CustomScence.Instance.OpenCustomMap();
                    break;

                case 4:
                    if (CustomScence.Instance != null)
                        CustomScence.Instance.OpenCustomLevel();
                    break;
            }
        }
    }
}
