using UnityEngine;

namespace StartScene
{
    public class AcvmentBtn : MonoBehaviour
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
                GameManager.Instance.isClient)
                return;

            if (CameraControl.Instance != null)
                CameraControl.Instance.MoveToAcvment();
            if (AcvmentManager.Instance != null)
                AcvmentManager.Instance.InitAcvment();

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