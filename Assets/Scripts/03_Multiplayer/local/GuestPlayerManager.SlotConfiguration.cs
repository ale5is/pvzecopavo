using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

public partial class GuestPlayerManager
{

    private static Slot CreatePlayer1()
    {
        Slot slot =
            new Slot();

        slot.playerName =
            "Jugador 1";

        slot.device =
            GuestDevice.None;

        slot.controls.enabled =
            true;

        slot.controls.SetMouse();

        slot.color =
            Color.white;

        return slot;
    }

    private static Slot CreatePlayer2()
    {
        Slot slot =
            new Slot();

        slot.playerName =
            "Jugador 2";

        slot.device =
            GuestDevice.None;

        slot.controls.enabled =
            false;

        slot.controls.SetWASD();

        slot.color =
            new Color(
                0.30f,
                0.65f,
                1.00f
            );

        return slot;
    }

    private static Slot CreatePlayer3()
    {
        Slot slot =
            new Slot();

        slot.playerName =
            "Jugador 3";

        slot.device =
            GuestDevice.None;

        slot.controls.enabled =
            false;

        slot.controls.SetArrows();

        slot.color =
            new Color(
                1.00f,
                0.55f,
                0.20f
            );

        return slot;
    }

    private static Slot CreatePlayer4()
    {
        Slot slot =
            new Slot();

        slot.playerName =
            "Jugador 4";

        slot.device =
            GuestDevice.None;

        slot.controls.enabled =
            false;

        slot.controls.SetGamepad(1);

        slot.color =
            new Color(
                0.75f,
                0.40f,
                1.00f
            );

        return slot;
    }

    private void EnsureFourSlots()
    {
        if (slots == null)
        {
            slots =
                new List<Slot>();
        }

        if (
            slots.Count == 3 &&
            slots[0] != null &&
            slots[0].playerName ==
                "Jugador 2"
        )
        {
            slots.Insert(
                0,
                CreatePlayer1()
            );
        }

        while (slots.Count < 4)
        {
            if (slots.Count == 0)
            {
                slots.Add(
                    CreatePlayer1()
                );
            }
            else if (slots.Count == 1)
            {
                slots.Add(
                    CreatePlayer2()
                );
            }
            else if (slots.Count == 2)
            {
                slots.Add(
                    CreatePlayer3()
                );
            }
            else
            {
                slots.Add(
                    CreatePlayer4()
                );
            }
        }

        if (slots.Count > 4)
        {
            slots.RemoveRange(
                4,
                slots.Count - 4
            );
        }
    }

    public void ResetControlsToDefaults()
    {
        EnsureFourSlots();

        slots[0].controls.enabled =
            true;

        slots[0].controls.SetMouse();

        slots[1].controls.enabled =
            false;

        slots[1].controls.SetWASD();

        slots[2].controls.enabled =
            false;

        slots[2].controls.SetArrows();

        slots[3].controls.enabled =
            false;

        slots[3].controls.SetGamepad(1);

        assignedWasdSlot = -1;
        assignedArrowsSlot = -1;
        assignedGamepadSlots.Clear();

        BuildPlayers();
    }

    public void SetPlayerKeyboard(
        int playerNumber)
    {
        Slot slot =
            GetSlot(playerNumber);

        if (slot == null)
            return;

        slot.controls.enabled =
            true;

        slot.controls.mode =
            GuestControlMode.Keyboard;

        BuildPlayers();
    }

    public void SetPlayerGamepad(
        int playerNumber,
        int gamepadNumber)
    {
        Slot slot =
            GetSlot(playerNumber);

        if (slot == null)
            return;

        slot.controls.enabled =
            true;

        slot.controls.SetGamepad(
            gamepadNumber
        );

        BuildPlayers();
    }

    public void SetPlayerMouse(
        int playerNumber)
    {
        Slot slot =
            GetSlot(playerNumber);

        if (slot == null)
            return;

        slot.controls.enabled =
            true;

        slot.controls.SetMouse();

        BuildPlayers();
    }

    public void DisablePlayer(
        int playerNumber)
    {
        Slot slot =
            GetSlot(playerNumber);

        if (slot == null)
            return;

        slot.controls.enabled =
            false;
        slot.controls.mode = GuestControlMode.Disabled;
        slot.controls.gamepadId = "";
        slot.device = GuestDevice.None;

        if (assignedWasdSlot == playerNumber - 1)
            assignedWasdSlot = -1;

        if (assignedArrowsSlot == playerNumber - 1)
            assignedArrowsSlot = -1;

        List<string> gamepadsToRemove = null;
        foreach (KeyValuePair<string, int> pair in assignedGamepadSlots)
        {
            if (pair.Value == playerNumber - 1)
            {
                if (gamepadsToRemove == null)
                    gamepadsToRemove = new List<string>();

                gamepadsToRemove.Add(pair.Key);
            }
        }

        if (gamepadsToRemove != null)
        {
            for (int i = 0; i < gamepadsToRemove.Count; i++)
                assignedGamepadSlots.Remove(gamepadsToRemove[i]);
        }

        BuildPlayers();
    }

    public void ApplyKeyboardPreset(
        int playerNumber,
        int preset)
    {
        Slot slot =
            GetSlot(playerNumber);

        if (slot == null)
            return;

        slot.controls.enabled =
            true;

        if (preset == 0)
        {
            slot.controls.SetWASD();
        }
        else if (preset == 1)
        {
            slot.controls.SetArrows();
        }
        else if (preset == 2)
        {
            slot.controls.SetIJKL();
        }
        else
        {
            slot.controls.SetWASD();
        }

        BuildPlayers();
    }

    private Slot GetSlot(
        int playerNumber)
    {
        int index =
            playerNumber - 1;

        if (
            index < 0 ||
            index >= slots.Count
        )
        {
            return null;
        }

        return slots[index];
    }

    private bool IsPlayer1MouseMode()
    {
        if (
            slots == null ||
            slots.Count == 0 ||
            slots[0] == null
        )
        {
            return true;
        }

        GuestControlProfile profile =
            ResolveControls(
                slots[0]
            );

        if (profile == null)
            return false;

        return profile.mode ==
            GuestControlMode.Mouse;
    }

    private GuestControlProfile ResolveControls(
        Slot slot)
    {
        if (slot == null)
            return null;

        if (
            slot.controls != null &&
            !slot.controls.enabled
        )
        {
            return null;
        }

        if (
            slot.controls != null &&
            slot.controls.enabled &&
            slot.controls.mode !=
                GuestControlMode.Disabled
        )
        {
            return slot.controls;
        }

        if (
            slot.device !=
            GuestDevice.None
        )
        {
            GuestControlProfile legacy =
                new GuestControlProfile();

            legacy.enabled =
                true;

            if (
                slot.device ==
                GuestDevice.KeyboardWASD
            )
            {
                legacy.SetWASD();
            }
            else if (
                slot.device ==
                GuestDevice.KeyboardArrows
            )
            {
                legacy.SetArrows();
            }
            else if (
                slot.device ==
                GuestDevice.KeyboardIJKL
            )
            {
                legacy.SetIJKL();
            }
            else if (
                slot.device ==
                GuestDevice.Gamepad1
            )
            {
                legacy.SetGamepad(1);
            }
            else if (
                slot.device ==
                GuestDevice.Gamepad2
            )
            {
                legacy.SetGamepad(2);
            }
            else if (
                slot.device ==
                GuestDevice.Gamepad3
            )
            {
                legacy.SetGamepad(3);
            }
            else if (
                slot.device ==
                GuestDevice.Gamepad4
            )
            {
                legacy.SetGamepad(4);
            }
            else
            {
                return null;
            }

            return legacy;
        }

        return null;
    }
}
