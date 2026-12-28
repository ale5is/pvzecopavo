using UnityEngine;

public partial class GuestPlayerManager
{

    private void OnPlayerConfirm(
        GuestPlayer player,
        PlantCard card,
        Grid grid)
    {
        if (
            player == null ||
            card == null ||
            grid == null
        )
        {
            return;
        }

        ConfirmRequested?.Invoke(
            player,
            card,
            grid
        );

        PlaceGuestPlant(
            player,
            card,
            grid
        );
    }

    private void PlaceGuestPlant(
        GuestPlayer player,
        PlantCard card,
        Grid grid)
    {
        if (
            player == null ||
            card == null ||
            grid == null
        )
        {
            return;
        }

        // Las cartas de la cinta no tienen recarga ni cuestan sol (NeedSun = 0).
        bool isBelt =
            beltCardSet.Contains(
                card
            );

        if (!isBelt && !card.CanPlace)
            return;

        int needSun =
            isBelt
                ? card.NeedSun
                : -1;

        if (seedBankContext == null)
            return;

        if (PlantManager.Instance == null)
            return;

        PlantType plantType =
            card.CardPlantType;

        if (
            plantType ==
            PlantType.Nope
        )
        {
            return;
        }

        PlantBase plant =
            PlantManager.Instance.GetNewPlant(
                plantType
            );

        if (plant == null)
            return;

        bool valid =
            seedBankContext.CheckPlant(
                plant,
                grid,
                needSun,
                player.Name
            );

        if (!valid)
        {
            Destroy(
                plant.gameObject
            );

            return;
        }

        int spCode =
            card.isImitater
                ? 2
                : 0;

        bool placed = seedBankContext.PlantConfirm(
            plant,
            grid,
            needSun,
            spCode,
            player.Name
        );

        if (!placed)
        {
            if (plant != null)
                Destroy(plant.gameObject);
            return;
        }

        if (isBelt)
        {
            // Igual que el jugador principal: la carta de la cinta se gasta al plantar.
            beltCardSet.Remove(
                card
            );

            player.ClearSelectedCard();

            seedBankContext.RemoveDropCard(
                card
            );
        }
        else
        {
            card.CanPlace = false;
        }
    }
}
