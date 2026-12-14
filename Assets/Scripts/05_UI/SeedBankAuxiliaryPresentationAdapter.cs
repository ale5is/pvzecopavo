using UnityEngine;

/// <summary>
/// Inspector-wired presentation boundary for SeedBank's conveyor, slot-machine
/// and world-space resource-counter views. Legacy facades remain available to
/// older callers while SeedBank no longer owns those presentation references.
/// </summary>
public sealed class SeedBankAuxiliaryPresentationAdapter : MonoBehaviour, ISeedBankAuxiliaryPresentation, ISeedBankResourcePresentation
{
    [SerializeField] private ConveyorBelt conveyorBelt;
    [SerializeField] private SlotMachine slotMachine;
    [SerializeField] private TextMesh sunNumText;
    [SerializeField] private TextMesh moonNumText;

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
}
