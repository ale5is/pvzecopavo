using UnityEngine;

/// <summary>
/// Owns the inactive Battle root, its LastStand button and the original entry-presentation bindings.
/// UIManager caches this lifecycle-neutral provider before Battle is activated.
/// </summary>
public sealed class BattleEntryPresentationAdapter : MonoBehaviour, IBattleEntryPresentation
{
    [SerializeField] private Shovel shovel;
    [SerializeField] private Glove glove;
    [SerializeField] private CreatePanel createPanel;
    [SerializeField] private GameObject lastStandButton;

    public GameObject BattleRoot => gameObject;
    public GameObject LastStandButton => lastStandButton;
    public Shovel BoundShovel => shovel;
    public Glove BoundGlove => glove;
    public CreatePanel BoundCreatePanel => createPanel;
    public GameObject BoundLastStandButton => lastStandButton;

    public void OpenBattleUI()
    {
        if (shovel != null)
            shovel.LvStart();

        if (glove != null)
            glove.LvStart();

        if (createPanel != null)
            createPanel.BattleUIOpen();
    }
}
