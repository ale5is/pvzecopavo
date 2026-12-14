using UnityEngine;

/// <summary>
/// Inspector-wired presentation boundary between SeedBank and its optional
/// conveyor/slot-machine views. The legacy view singletons remain available
/// to older callers while SeedBank no longer reaches them directly.
/// </summary>
public sealed class SeedBankAuxiliaryPresentationAdapter : MonoBehaviour, ISeedBankAuxiliaryPresentation
{
    [SerializeField] private ConveyorBelt conveyorBelt;
    [SerializeField] private SlotMachine slotMachine;

    public bool HasConveyorBelt => conveyorBelt != null;
    public bool HasSlotMachine => slotMachine != null;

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
}
