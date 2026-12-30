using UnityEngine;

[DisallowMultipleComponent]
public sealed class StartSceneManagerPresentationAdapter : MonoBehaviour, IStartSceneManagerView
{
    [SerializeField] private Animator backLeft;
    [SerializeField] private Animator backCenter;
    [SerializeField] private Animator backRight;
    [SerializeField] private Transform almanacTransform;
    [SerializeField] private Transform storeTransform;
    [SerializeField] private TextMesh adventureText;

    public Animator BackLeft => backLeft;
    public Animator BackCenter => backCenter;
    public Animator BackRight => backRight;
    public Transform AlmanacTransform => almanacTransform;
    public Transform StoreTransform => storeTransform;
    public TextMesh AdventureText => adventureText;
}
