using UnityEngine;

/// <summary>
/// Keeps the original Shovel, Glove and CreatePanel references on the inactive Battle root.
/// UIManager caches this lifecycle-neutral provider before Battle is activated.
/// </summary>
public sealed class BattleEntryPresentationAdapter : MonoBehaviour, IBattleEntryPresentation
{
    [SerializeField] private Shovel shovel;
    [SerializeField] private Glove glove;
    [SerializeField] private CreatePanel createPanel;

    public Shovel BoundShovel => shovel;
    public Glove BoundGlove => glove;
    public CreatePanel BoundCreatePanel => createPanel;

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
