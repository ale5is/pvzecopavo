using UnityEngine;

/// <summary>
/// Keeps the original Shovel, Glove and CreatePanel component references on the
/// active Canvas root, including the Shovel object while its Battle parent is inactive.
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
