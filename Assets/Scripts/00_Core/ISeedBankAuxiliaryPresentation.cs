public interface ISeedBankAuxiliaryPresentation
{
    bool HasConveyorBelt { get; }
    bool HasSlotMachine { get; }

    void RemoveConveyorCard(PlantCard card);
    bool AddConveyorCard(PlantCard card);
    void ClearConveyorCards();
    void StartConveyorMove();
    void StartConveyorMoveBack(bool fade);
    void StartSlotMachineMove();
    void StartSlotMachineMoveBack(bool fade);
}
