using UnityEngine;

[DisallowMultipleComponent]
public sealed class WorldLightingPresentationAdapter : MonoBehaviour, IWorldLightingPresentation
{
    [SerializeField] private Lightning lightning;

    public Lightning Lightning => lightning;

    private void OnEnable()
    {
        WorldLightingPresentationRegistry.Register(this);
    }

    private void OnDisable()
    {
        WorldLightingPresentationRegistry.Unregister(this);
    }

    private void OnDestroy()
    {
        WorldLightingPresentationRegistry.Unregister(this);
    }
}
