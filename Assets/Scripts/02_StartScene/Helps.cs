using UnityEngine;

namespace StartScene
{
    public class Helps : MonoBehaviour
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
            if (MyTool.IsPointerOverGameObject())
                return;

            if (spriteRenderer != null && EnterGreen != null)
                spriteRenderer.sprite = EnterGreen;

            PlayAudio(GameManager.Instance != null && GameManager.Instance.AudioConf != null
                ? GameManager.Instance.AudioConf.Bleep
                : null);
        }

        private void OnMouseExit()
        {
            if (spriteRenderer != null)
                spriteRenderer.sprite = ExitSprite;
        }

        private void OnMouseDown()
        {
            if (MyTool.IsPointerOverGameObject())
                return;

            if (GameManager.Instance != null && GameManager.Instance.AudioConf != null)
            {
                AudioConf audio = GameManager.Instance.AudioConf;
                PlayAudio(Random.Range(0, 2) == 1 ? audio.Tap : audio.Tap2);
                PlayAudio(audio.Paper);
            }

            if (CameraControl.Instance != null)
                CameraControl.Instance.SetPosition(new Vector2(25f, -50f));
        }

        private void PlayAudio(AudioClip clip)
        {
            if (clip != null && AudioManager.Instance != null)
                AudioManager.Instance.PlayEFAudio(clip, transform.position, isAll: true);
        }
    }
}