using UnityEngine;

[DisallowMultipleComponent]
public sealed class GloveViewAdapter : MonoBehaviour, IGloveView
{
    [SerializeField] private Sprite allGlove1;
    [SerializeField] private Sprite allGlove2;
    [SerializeField] private Sprite plantGlove1;
    [SerializeField] private Sprite plantGlove2;
    [SerializeField] private Sprite zombieGlove1;
    [SerializeField] private Sprite zombieGlove2;

    private Transform gloveImage;

    public Transform GloveImage
    {
        get
        {
            if (gloveImage == null)
            {
                gloveImage = transform.Find("glove");
                if (gloveImage == null)
                    Debug.LogError("[GloveViewAdapter] Expected the original child named 'glove'.", this);
            }

            return gloveImage;
        }
    }

    public Sprite AllGlove1
    {
        get => allGlove1;
        set => allGlove1 = value;
    }

    public Sprite AllGlove2
    {
        get => allGlove2;
        set => allGlove2 = value;
    }

    public Sprite PlantGlove1
    {
        get => plantGlove1;
        set => plantGlove1 = value;
    }

    public Sprite PlantGlove2
    {
        get => plantGlove2;
        set => plantGlove2 = value;
    }

    public Sprite ZombieGlove1
    {
        get => zombieGlove1;
        set => zombieGlove1 = value;
    }

    public Sprite ZombieGlove2
    {
        get => zombieGlove2;
        set => zombieGlove2 = value;
    }
}
