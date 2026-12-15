using UnityEngine;

namespace StartScene
{
    public class AcvmentBackBtn : MonoBehaviour
    {
        public SpriteRenderer REnderer;

        private void OnMouseEnter()
        {
            if (MyTool.IsPointerOverGameObject())
                return;

            if (REnderer != null)
                REnderer.enabled = true;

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
                REnderer.enabled = false;
        }

        private void OnMouseDown()
        {
            if (MyTool.IsPointerOverGameObject() ||
                GameManager.Instance == null ||
                GameManager.Instance.isClient ||
                CameraControl.Instance == null)
                return;

            CameraControl.Instance.InAcvment = false;
            CameraControl.Instance.MoveTo(new Vector2(0f, -30f), null);

            if (AudioManager.Instance != null &&
                GameManager.Instance.AudioConf != null &&
                GameManager.Instance.AudioConf.GraveButton != null)
            {
                AudioManager.Instance.PlayEFAudio(
                    GameManager.Instance.AudioConf.GraveButton,
                    transform.position,
                    isAll: true
                );
            }
        }
    }
}