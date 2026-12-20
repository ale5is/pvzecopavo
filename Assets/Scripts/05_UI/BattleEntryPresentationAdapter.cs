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

    public bool HasLastStandButton => lastStandButton != null;
    public Shovel BoundShovel => shovel;
    public Glove BoundGlove => glove;
    public CreatePanel BoundCreatePanel => createPanel;

    public void SetBattleRootActive(bool active)
    {
        gameObject.SetActive(active);
    }

    public void SetBattleRootScale(Vector3 scale)
    {
        transform.localScale = scale;
    }

    public void SetLastStandButtonActive(bool active)
    {
        if (lastStandButton != null)
            lastStandButton.SetActive(active);
    }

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
