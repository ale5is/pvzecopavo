using UnityEngine;

[DisallowMultipleComponent]
public sealed class OnlineSeedBankViewAdapter : MonoBehaviour, IOnlineSeedBankView
{
    [SerializeField] private Transform group;

    public Transform Group
    {
        get => group;
        set => group = value;
    }
}
