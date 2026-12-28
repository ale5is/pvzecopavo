using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public partial class GuestPlayerManager
{

    private void UpdateAutoAssignment()
    {
        if (!autoAssignGuests)
            return;

        CleanupAssignments();

        if (wasdBinding != null && wasdBinding.enabled)
        {
            if (InputCompat.GetKeyDown(wasdBinding.deactivateKey))
            {
                DeactivateKeyboardAssignment(ref assignedWasdSlot);
            }
            else if (InputCompat.GetKeyDown(wasdBinding.activateKey))
            {
                ActivateKeyboardAssignment(
                    AutoJoinInput.WASD,
                    ref assignedWasdSlot
                );
            }
        }

        if (arrowsBinding != null && arrowsBinding.enabled)
        {
            if (InputCompat.GetKeyDown(arrowsBinding.deactivateKey))
            {
                DeactivateKeyboardAssignment(ref assignedArrowsSlot);
            }
            else if (InputCompat.GetKeyDown(arrowsBinding.activateKey))
            {
                ActivateKeyboardAssignment(
                    AutoJoinInput.Arrows,
                    ref assignedArrowsSlot
                );
            }
        }

#if ENABLE_INPUT_SYSTEM
        if (gamepadBinding != null && gamepadBinding.enabled)
        {
            IReadOnlyList<InputDevice> pads = GamepadGuestInput.Pads;

            for (int i = 0; i < pads.Count; i++)
            {
                InputDevice pad = pads[i];
                if (pad == null)
                    continue;

                string id = GamepadGuestInput.PadId(pad);

                if (IsAssignedGamepad(id))
                {
                    if (GamepadGuestInput.SelectButtonPressed(pad))
                    {
                        int slotIndex = assignedGamepadSlots[id];
                        DeactivateSlot(slotIndex);
                        assignedGamepadSlots.Remove(id);
                        return;
                    }

                    continue;
                }

                if (GamepadGuestInput.SelectButtonPressed(pad))
                    continue;

                if (GamepadGuestInput.StartButtonPressed(pad))
                {
                    int slotIndex = FindFreeGuestSlot();
                    if (slotIndex < 0)
                        continue;

                    Slot slot = slots[slotIndex];
                    slot.device = GuestDevice.None;
                    slot.controls.enabled = true;
                    slot.controls.SetGamepad(
                        id,
                        Mathf.Clamp(i + 1, 1, 4)
                    );

                    assignedGamepadSlots[id] = slotIndex;
                    BuildPlayers();
                    return;
                }
            }
        }
#endif
    }

    private void CleanupAssignments()
    {
        if (assignedWasdSlot >= 0 && !IsGuestSlotActive(assignedWasdSlot))
            assignedWasdSlot = -1;

        if (assignedArrowsSlot >= 0 && !IsGuestSlotActive(assignedArrowsSlot))
            assignedArrowsSlot = -1;

        List<string> remove = null;

#if ENABLE_INPUT_SYSTEM
        IReadOnlyList<InputDevice> pads = GamepadGuestInput.Pads;
#endif

        foreach (KeyValuePair<string, int> pair in assignedGamepadSlots)
        {
            bool removeAssignment = !IsGuestSlotActive(pair.Value);

#if ENABLE_INPUT_SYSTEM
            if (!removeAssignment)
            {
                bool connected = false;

                for (int i = 0; i < pads.Count; i++)
                {
                    if (pads[i] != null &&
                        GamepadGuestInput.PadId(pads[i]) == pair.Key)
                    {
                        connected = true;
                        break;
                    }
                }

                if (!connected)
                    removeAssignment = true;
            }
#endif

            if (removeAssignment)
            {
                if (remove == null)
                    remove = new List<string>();

                remove.Add(pair.Key);
                DeactivateSlot(pair.Value);
            }
        }

        if (remove == null)
            return;

        for (int i = 0; i < remove.Count; i++)
            assignedGamepadSlots.Remove(remove[i]);
    }

    private bool IsGuestSlotActive(int index)
    {
        if (index < 1 || index >= slots.Count)
            return false;

        Slot slot = slots[index];
        if (slot == null || slot.controls == null)
            return false;

        return slot.controls.enabled &&
               slot.controls.mode != GuestControlMode.Disabled &&
               slot.controls.mode != GuestControlMode.Mouse;
    }

    private int FindFreeGuestSlot()
    {
        for (int i = 1; i < 4; i++)
        {
            if (!IsGuestSlotActive(i))
                return i;
        }

        return -1;
    }

    private void ActivateKeyboardAssignment(
        AutoJoinInput inputType,
        ref int assignedSlot)
    {
        if (assignedSlot >= 1 && IsGuestSlotActive(assignedSlot))
            return;

        int slotIndex = FindFreeGuestSlot();
        if (slotIndex < 0)
            return;

        Slot slot = slots[slotIndex];
        slot.device = GuestDevice.None;
        slot.controls.enabled = true;

        if (inputType == AutoJoinInput.WASD)
            slot.controls.SetWASD();
        else
            slot.controls.SetArrows();

        assignedSlot = slotIndex;
        BuildPlayers();
    }

    private void DeactivateKeyboardAssignment(ref int assignedSlot)
    {
        if (assignedSlot < 1)
        {
            assignedSlot = -1;
            return;
        }

        DeactivateSlot(assignedSlot);
        assignedSlot = -1;
    }

    private bool IsAssignedGamepad(string id)
    {
        return !string.IsNullOrEmpty(id) &&
               assignedGamepadSlots.ContainsKey(id) &&
               IsGuestSlotActive(assignedGamepadSlots[id]);
    }

    private void DeactivateSlot(int index)
    {
        if (index < 1 || index >= slots.Count)
            return;

        Slot slot = slots[index];
        if (slot == null)
            return;

        slot.controls.enabled = false;
        slot.controls.mode = GuestControlMode.Disabled;
        slot.controls.gamepadId = "";
        slot.device = GuestDevice.None;
        BuildPlayers();
    }
}
