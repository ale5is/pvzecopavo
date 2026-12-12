using UnityEngine;

namespace StartScene
{
    public class MultiplayerBackButton : MonoBehaviour
    {
        public Renderer REnderer;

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
                    transform.position,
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
            if (MyTool.IsPointerOverGameObject())
                return;

            if (CameraControl.Instance != null)
                CameraControl.Instance.MoveTo(new Vector2(0f, -30f), null);

            if (AudioManager.Instance != null &&
                GameManager.Instance != null &&
                GameManager.Instance.AudioConf != null &&
                GameManager.Instance.AudioConf.ButtonClick != null)
            {
                AudioManager.Instance.PlayEFAudio(
                    GameManager.Instance.AudioConf.ButtonClick,
                    transform.position,
                    isAll: true
                );
            }
        }
    }
}