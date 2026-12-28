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

    public void BuildPlayers()
    {
        EnsureFourSlots();

        List<GuestPlayer> rebuiltPlayers =
            new List<GuestPlayer>();

        for (int i = 0; i < 4; i++)
        {
            Slot slot = slots[i];

            if (slot == null)
            {
                RemovePlayerFromSlot(i);
                continue;
            }

            GuestControlProfile profile =
                ResolveControls(slot);

            bool shouldBeActive =
                profile != null &&
                profile.enabled &&
                profile.mode != GuestControlMode.Mouse &&
                profile.mode != GuestControlMode.Disabled;

            if (!shouldBeActive)
            {
                RemovePlayerFromSlot(i);
                continue;
            }

            GuestPlayer existingPlayer;

            if (
                playersBySlot.TryGetValue(i, out existingPlayer) &&
                existingPlayer != null &&
                playerProfilesBySlot.TryGetValue(i, out GuestControlProfile previousProfile) &&
                ProfilesMatch(previousProfile, profile)
            )
            {
                rebuiltPlayers.Add(existingPlayer);
                continue;
            }

            RemovePlayerFromSlot(i);

            GuestInput input =
                GuestInput.Create(profile);

            if (input == null)
                continue;

            GameObject cursorVisual =
                slot.cursorVisual != null
                    ? slot.cursorVisual
                    : defaultCursorVisual;

            TextMesh cursorText =
                slot.cursorText != null
                    ? slot.cursorText
                    : defaultCursorText;

            GuestPlayer player =
                new GuestPlayer(
                    slot.playerName,
                    slot.color,
                    input,
                    i + 1,
                    cursorVisual,
                    cursorText,
                    cursorSizeFactor,
                    cursorOffset,
                    tintTextWithPlayerColor,
                    showPlayerName
                );

            player.ConfirmRequested +=
                OnPlayerConfirm;

            playersBySlot[i] = player;
            playerProfilesBySlot[i] = profile.Clone();
            rebuiltPlayers.Add(player);
        }

        Players.Clear();
        Players.AddRange(rebuiltPlayers);
    }

    private void RemovePlayerFromSlot(int slotIndex)
    {
        GuestPlayer player;

        if (playersBySlot.TryGetValue(slotIndex, out player))
        {
            if (player != null)
                player.Destroy();

            playersBySlot.Remove(slotIndex);
        }

        playerProfilesBySlot.Remove(slotIndex);
    }

    private static bool ProfilesMatch(
        GuestControlProfile a,
        GuestControlProfile b)
    {
        if (a == null || b == null)
            return false;

        return
            a.enabled == b.enabled &&
            a.mode == b.mode &&
            a.gamepadNumber == b.gamepadNumber &&
            a.gamepadId == b.gamepadId &&
            a.up == b.up &&
            a.down == b.down &&
            a.left == b.left &&
            a.right == b.right &&
            a.previousCard == b.previousCard &&
            a.nextCard == b.nextCard &&
            a.confirm == b.confirm &&
            a.cancel == b.cancel;
    }
}
