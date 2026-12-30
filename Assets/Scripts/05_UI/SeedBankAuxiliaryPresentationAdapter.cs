using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Inspector-wired presentation boundary for SeedBank's conveyor, slot-machine
/// and world-space resource-counter views. Legacy facades remain available to
/// older callers while SeedBank no longer owns those presentation references.
/// </summary>
public sealed class SeedBankAuxiliaryPresentationAdapter : MonoBehaviour, ISeedBankAuxiliaryPresentation, ISeedBankResourcePresentation, ISeedBankCardSelectionPresentation, ISeedBankCardAnimationRegistry
{
    [SerializeField] private ConveyorBelt conveyorBelt;
    [SerializeField] private SlotMachine slotMachine;
    [SerializeField] private TextMesh sunNumText;
    [SerializeField] private TextMesh moonNumText;

    private readonly List<UIPlantCardAnimation> activeCardAnimations = new List<UIPlantCardAnimation>();

    public bool HasConveyorBelt => conveyorBelt != null;
    public bool HasSlotMachine => slotMachine != null;

    public void SetSunAmount(string value)
    {
        if (sunNumText != null)
            sunNumText.text = value;
    }

    public void SetMoonAmount(string value)
    {
        if (moonNumText != null)
            moonNumText.text = value;
    }

    public void RemoveConveyorCard(PlantCard card)
    {
        if (conveyorBelt != null)
            conveyorBelt.RemoveCard(card);
    }

    public bool AddConveyorCard(PlantCard card)
    {
        if (conveyorBelt == null || card == null)
            return false;

        conveyorBelt.AddCard(card);
        return true;
    }

    public void ClearConveyorCards()
    {
        if (conveyorBelt != null && conveyorBelt.BeltCards != null)
            conveyorBelt.BeltCards.Clear();
    }

    public void StartConveyorMove()
    {
        if (conveyorBelt != null)
            conveyorBelt.StartMove();
    }

    public void StartConveyorMoveBack(bool fade)
    {
        if (conveyorBelt != null)
            conveyorBelt.StartMoveBack(fade);
    }

    public void StartSlotMachineMove()
    {
        if (slotMachine != null)
            slotMachine.StartMove();
    }

    public void StartSlotMachineMoveBack(bool fade)
    {
        if (slotMachine != null)
            slotMachine.StartMoveBack(fade);
    }

    public void PlayChooseAnimation(UIPlantCardNC cardInfo, PlantCard target, bool needAnimation = true)
    {
        if (!needAnimation ||
            cardInfo == null ||
            target == null ||
            Camera.main == null ||
            PoolManager.Instance == null ||
            GameManager.Instance == null ||
            GameManager.Instance.GameConf == null ||
            UIManager.Instance == null)
        {
            return;
        }

        Vector2 targetScreenPosition = Camera.main.WorldToScreenPoint(target.transform.position);
        if (GameManager.Instance.GameConf.CardSlotAnimation == null)
            return;

        GameObject animationObject = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.CardSlotAnimation);
        UIPlantCardAnimation animation = animationObject != null
            ? animationObject.GetComponent<UIPlantCardAnimation>()
            : null;
        if (animation == null)
        {
            if (animationObject != null)
                Object.Destroy(animationObject);
            return;
        }

        animation.transform.SetParent(UIManager.Instance.transform);
        animation.CreateInit(cardInfo.transform.position, cardInfo, target, this);
        animation.PlayChooseAnimation(targetScreenPosition, false);
    }

    public void PlayClearChooseAnimation(UIPlantCardNC cardInfo, PlantCard target, bool needAnimation = true)
    {
        if (!needAnimation ||
            cardInfo == null ||
            target == null ||
            Camera.main == null ||
            PoolManager.Instance == null ||
            GameManager.Instance == null ||
            GameManager.Instance.GameConf == null ||
            UIManager.Instance == null)
        {
            return;
        }

        if (GameManager.Instance.GameConf.CardSlotAnimation == null)
            return;

        GameObject animationObject = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.CardSlotAnimation);
        UIPlantCardAnimation animation = animationObject != null
            ? animationObject.GetComponent<UIPlantCardAnimation>()
            : null;
        if (animation == null)
        {
            if (animationObject != null)
                Object.Destroy(animationObject);
            return;
        }

        if (UIManager.Instance == null)
        {
            animation.DestroyThis();
            return;
        }

        animation.transform.SetParent(UIManager.Instance.transform);
        Vector2 initialScreenPosition = Camera.main.WorldToScreenPoint(target.transform.position);
        animation.CreateInit(initialScreenPosition, cardInfo, target, this);
        animation.PlayChooseAnimation(cardInfo.transform.position, true);
    }

    public void RegisterAnimation(IList<UIPlantCardAnimation> registry, UIPlantCardAnimation animation)
    {
        if (registry != null && animation != null && !registry.Contains(animation))
            registry.Add(animation);
    }

    public void RegisterCardAnimation(UIPlantCardAnimation animation)
    {
        if (animation != null && !activeCardAnimations.Contains(animation))
            activeCardAnimations.Add(animation);
    }

    public void UnregisterCardAnimation(UIPlantCardAnimation animation)
    {
        if (animation != null)
            activeCardAnimations.Remove(animation);
    }

    public void UnregisterAnimation(IList<UIPlantCardAnimation> registry, UIPlantCardAnimation animation)
    {
        if (registry != null && animation != null)
            registry.Remove(animation);
    }

    public void ClearAnimations(IList<UIPlantCardAnimation> registry)
    {
        for (int i = activeCardAnimations.Count - 1; i >= 0; i--)
        {
            UIPlantCardAnimation animation = activeCardAnimations[i];
            if (animation != null)
                animation.DestroyThis();
            else
                activeCardAnimations.RemoveAt(i);
        }

        activeCardAnimations.Clear();

        if (registry == null)
            return;

        for (int i = registry.Count - 1; i >= 0; i--)
        {
            UIPlantCardAnimation animation = registry[i];
            if (animation != null)
                animation.DestroyThis();
            else
                registry.RemoveAt(i);
        }

        registry.Clear();
    }
}
