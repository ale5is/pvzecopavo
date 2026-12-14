using System;
using SocketSave;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class DropCardSpawnServiceMigration
    {
        private sealed class TestCard : IDropCardSpawnedCard
        {
            public int OnlineId { get; set; }
        }

        private sealed class TestReceiver : IDropCardSpawnReceiver
        {
            public string LastRoute { get; private set; }
            public PlantType PlantType { get; private set; }
            public ZombieType ZombieType { get; private set; }
            public Vector2 Position { get; private set; }
            public bool IsLeft { get; private set; }
            public float JumpOffset { get; private set; }
            public TestCard CardToReturn { get; set; } = new TestCard();

            public IDropCardSpawnedCard SpawnReplicatedDrop(PlantType plantType,
                ZombieType zombieType, Vector2 position, bool isLeft, float jumpOffset)
            {
                LastRoute = "Drop";
                PlantType = plantType;
                ZombieType = zombieType;
                Position = position;
                IsLeft = isLeft;
                JumpOffset = jumpOffset;
                return CardToReturn;
            }

            public IDropCardSpawnedCard SpawnReplicatedSky(PlantType plantType,
                ZombieType zombieType, Vector2 position)
            {
                LastRoute = "FromSky";
                PlantType = plantType;
                ZombieType = zombieType;
                Position = position;
                return CardToReturn;
            }

            public IDropCardSpawnedCard SpawnReplicatedConveyor(PlantType plantType,
                ZombieType zombieType)
            {
                LastRoute = "Conveyor";
                PlantType = plantType;
                ZombieType = zombieType;
                return CardToReturn;
            }
        }

        public static void ValidateCurrentProject()
        {
            DropCardSpawnService service = new DropCardSpawnService();
            CardType type = new CardType((PlantType)7, (ZombieType)9);
            Vector2 position = new Vector2(2.5f, -1.25f);

            CardSpawn drop = service.CreateDropSpawn(41, type, position, true, 0.37f);
            if (drop.OnlineId != 41 || drop.spawnType != SpawnCardType.Drop ||
                drop.cardType != type || drop.SpaPos != position ||
                drop.TwoFloat.x != 0f || drop.TwoFloat.y != 0.37f)
                throw new InvalidOperationException("Drop CardSpawn factory changed the existing wire payload.");

            CardSpawn sky = service.CreateSkySpawn(42, type, position);
            if (sky.OnlineId != 42 || sky.spawnType != SpawnCardType.FromSky ||
                sky.cardType != type || sky.SpaPos != position || sky.TwoFloat != Vector2.zero)
                throw new InvalidOperationException("FromSky CardSpawn factory changed the existing wire payload.");

            CardSpawn conveyor = service.CreateConveyorSpawn(43, type);
            if (conveyor.OnlineId != 43 || conveyor.spawnType != SpawnCardType.ConveyerBelt ||
                conveyor.cardType != type || conveyor.SpaPos != Vector2.zero ||
                conveyor.TwoFloat != Vector2.zero)
                throw new InvalidOperationException("Conveyor CardSpawn factory changed the existing wire payload.");

            TestReceiver receiver = new TestReceiver();
            if (service.Receive(null, receiver) ||
                service.Receive(drop, null) ||
                service.Receive(new CardSpawn { spawnType = SpawnCardType.Drop }, receiver) ||
                service.Receive(new CardSpawn { spawnType = SpawnCardType.Normal, cardType = type }, receiver))
                throw new InvalidOperationException("Invalid or unsupported CardSpawn payload was accepted.");

            if (!service.Receive(drop, receiver) || receiver.LastRoute != "Drop" ||
                receiver.PlantType != type.plantType || receiver.ZombieType != type.zombieType ||
                receiver.Position != position || !receiver.IsLeft || receiver.JumpOffset != 0.37f ||
                receiver.CardToReturn.OnlineId != 41)
                throw new InvalidOperationException("Drop CardSpawn did not route its exact parameters and OnlineId.");

            CardSpawn rightDrop = service.CreateDropSpawn(44, type, position, false, 0.61f);
            if (!service.Receive(rightDrop, receiver) || receiver.IsLeft || receiver.JumpOffset != 0.61f)
                throw new InvalidOperationException("Drop direction/offset decoding changed.");

            if (!service.Receive(sky, receiver) || receiver.LastRoute != "FromSky" ||
                receiver.Position != position || receiver.CardToReturn.OnlineId != 42)
                throw new InvalidOperationException("FromSky CardSpawn routing or identity assignment failed.");

            if (!service.Receive(conveyor, receiver) || receiver.LastRoute != "Conveyor" ||
                receiver.CardToReturn.OnlineId != 43)
                throw new InvalidOperationException("Conveyor CardSpawn routing or identity assignment failed.");

            receiver.CardToReturn = null;
            if (service.Receive(drop, receiver))
                throw new InvalidOperationException("CardSpawn with a failed card creation was reported as successful.");

            Debug.Log("[DropCardSpawnServiceMigration] PASS: all three wire payloads, dispatch, invalid input, creation failure and OnlineId assignment.");
        }
    }
}
