# SeedBank auxiliary presentation extraction

- `SeedBank` now depends on `ISeedBankAuxiliaryPresentation` instead of calling `ConveyorBelt.Instance` or `SlotMachine.Instance`.
- `SeedBankAuxiliaryPresentationAdapter` is attached to the existing `Main Camera/SeedBankOffline` object and serializes the existing ConveyorBelt and SlotMachine components.
- ConveyorBelt and SlotMachine now serialize their existing SeedBank dependency instead of looking it up through `SeedBank.Instance`.
- No GameObjects were created, deleted or reparented. Existing Transform values, sibling indices and GlobalObjectIds were checked across the migration.
- Preview integration exercised conveyor card add/remove/clear and safe move dispatch.
- Sun/Moon counter TextMesh components retain their original GlobalObjectIds and are now owned by the adapter through `ISeedBankResourcePresentation`; SeedBank keeps compatible `UpdateSunNum`/`UpdateMoonNum` facades.
- Scene: `Assets/Scenes/CameraPresentation.unity`; adapter GlobalObjectId: `GlobalObjectId_V1-2-41e120f4e7f39da45afe440109b91417-5674-0`.
