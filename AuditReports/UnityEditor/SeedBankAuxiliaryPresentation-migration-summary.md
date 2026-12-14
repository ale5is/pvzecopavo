# SeedBank auxiliary presentation extraction

- `SeedBank` now depends on `ISeedBankAuxiliaryPresentation` instead of calling `ConveyorBelt.Instance` or `SlotMachine.Instance`.
- `SeedBankAuxiliaryPresentationAdapter` is attached to the existing `Main Camera/SeedBankOffline` object and serializes the existing ConveyorBelt and SlotMachine components.
- ConveyorBelt and SlotMachine now serialize their existing SeedBank dependency instead of looking it up through `SeedBank.Instance`.
- No GameObjects were created, deleted or reparented. Existing Transform values, sibling indices and GlobalObjectIds were checked across the migration.
- Preview integration exercised conveyor card add/remove/clear and safe move dispatch.
- Scene: `Assets/Scenes/level0.unity`; adapter GlobalObjectId: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5674-0`.
