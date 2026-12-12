using UnityEngine;

namespace StartScene
{
    public class SwampStone : MonoBehaviour
    {
        public Sprite MapSprite;
        public Sprite LightSprite;

        private Sprite originalSprite;
        private SpriteRenderer spriteRenderer;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            if (spriteRenderer != null)
                originalSprite = spriteRenderer.sprite;
        }

        private void OnMouseEnter()
        {
            if (MyTool.IsPointerOverGameObject() ||
                (GameManager.Instance != null && GameManager.Instance.isOnline))
                return;

            if (spriteRenderer != null && LightSprite != null)
                spriteRenderer.sprite = LightSprite;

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
            if (spriteRenderer != null)
                spriteRenderer.sprite = originalSprite;
        }

        private void OnMouseDown()
        {
            if (MyTool.IsPointerOverGameObject())
                return;

            // Map selection is handled by SelectMap; keep this legacy marker inert.
        }
    }
}