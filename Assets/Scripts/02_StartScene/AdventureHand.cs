using UnityEngine;

namespace StartScene
{
    public class AdventureHand : MonoBehaviour
    {
        public static AdventureHand Instance;
        public Transform Masks;

        private Animator animator;

        private void Awake()
        {
            Instance = this;
            animator = GetComponent<Animator>();
        }

        public void StartPlay()
        {
            transform.localScale = new Vector3(2.2f, 2.2f, 1f);
            if (Masks != null)
                Masks.localScale = new Vector3(1.43f, 1f, 1f);
            if (animator != null)
                animator.Play("anim", 0, 0f);
        }

        public void AnimEvent()
        {
            if (Masks != null)
                Masks.localScale = Vector3.zero;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}