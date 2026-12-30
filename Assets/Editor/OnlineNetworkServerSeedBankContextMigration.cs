using System;
using System.Reflection;
using Unity.Netcode;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class OnlineNetworkServerSeedBankContextMigration
    {
        public static void ValidateCurrentProject()
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo contextField = typeof(OnlineNetworkServer).GetField(
                "seedBankNetworkContext", privateInstance);
            FieldInfo placementField = typeof(OnlineNetworkServer).GetField(
                "placementContext", privateInstance);
            MethodInfo serverAwake = typeof(OnlineNetworkServer).GetMethod("Awake", privateInstance);
            MethodInfo seedBankAwake = typeof(SeedBank).GetMethod("Awake", privateInstance);
            MethodInfo seedBankOnDestroy = typeof(SeedBank).GetMethod("OnDestroy", privateInstance);

            if (contextField == null || !contextField.IsNotSerialized ||
                placementField == null || !placementField.IsNotSerialized ||
                placementField.FieldType != typeof(IOnlinePlacementContext) ||
                serverAwake == null || seedBankAwake == null || seedBankOnDestroy == null ||
                !typeof(ISeedBankNetworkContext).IsAssignableFrom(typeof(SeedBank)) ||
                !typeof(IOnlinePlacementContext).IsAssignableFrom(typeof(ISeedBankNetworkContext)))
                throw new InvalidOperationException("OnlineNetworkServer/SeedBank network context contract is incomplete.");

            GameObject serverFirstObject = new GameObject("OnlineNetworkServer SeedBank Server First");
            GameObject bankSecondObject = new GameObject("OnlineNetworkServer SeedBank Bank Second");
            GameObject bankFirstObject = new GameObject("OnlineNetworkServer SeedBank Bank First");
            GameObject serverSecondObject = new GameObject("OnlineNetworkServer SeedBank Server Second");
            ISeedBankNetworkContext previousContext = SeedBankNetworkContextRegistry.Current;

            try
            {
                SeedBankNetworkContextRegistry.Unregister(previousContext);
                OnlineNetworkServer serverFirst = CreateServer(serverFirstObject, serverAwake);
                SeedBank bankSecond = bankSecondObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankSecond, null);
                if (!ReferenceEquals(SeedBankNetworkContextRegistry.Current, bankSecond))
                    throw new InvalidOperationException("SeedBank did not register the server network context.");
                AssertBoundContext(contextField, placementField, serverFirst, bankSecond,
                    "OnlineNetworkServer Awake before SeedBank Awake");

                seedBankOnDestroy.Invoke(bankSecond, null);
                if (contextField.GetValue(serverFirst) != null || placementField.GetValue(serverFirst) != null)
                    throw new InvalidOperationException("OnlineNetworkServer retained the destroyed SeedBank context or placement capability.");
                if (SeedBankNetworkContextRegistry.Current != null)
                    throw new InvalidOperationException("SeedBank did not unregister the server network context on destruction.");

                UnityEngine.Object.DestroyImmediate(bankSecondObject);
                UnityEngine.Object.DestroyImmediate(serverFirstObject);

                SeedBank bankFirst = bankFirstObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankFirst, null);
                if (!ReferenceEquals(SeedBankNetworkContextRegistry.Current, bankFirst))
                    throw new InvalidOperationException("SeedBank-first Awake did not register the server network context.");
                OnlineNetworkServer serverSecond = CreateServer(serverSecondObject, serverAwake);
                AssertBoundContext(contextField, placementField, serverSecond, bankFirst,
                    "SeedBank Awake before OnlineNetworkServer Awake");

                seedBankOnDestroy.Invoke(bankFirst, null);
                if (contextField.GetValue(serverSecond) != null || placementField.GetValue(serverSecond) != null)
                    throw new InvalidOperationException("OnlineNetworkServer did not unbind the matching SeedBank context and placement capability.");

                Debug.Log("[OnlineNetworkServerSeedBankContextMigration] PASS: authoritative network context binds in either Awake order and unbinds the matching SeedBank.");
            }
            finally
            {
                SeedBankNetworkContextRegistry.Unregister(SeedBankNetworkContextRegistry.Current);
                if (previousContext is UnityEngine.Object previousObject && previousObject == null)
                    previousContext = null;
                if (previousContext != null)
                    SeedBankNetworkContextRegistry.Register(previousContext);
                if (bankSecondObject != null) UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (serverFirstObject != null) UnityEngine.Object.DestroyImmediate(serverFirstObject);
                if (bankFirstObject != null) UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (serverSecondObject != null) UnityEngine.Object.DestroyImmediate(serverSecondObject);
            }
        }

        private static OnlineNetworkServer CreateServer(GameObject target, MethodInfo awake)
        {
            target.AddComponent<NetworkObject>();
            OnlineNetworkServer server = target.AddComponent<OnlineNetworkServer>();
            awake.Invoke(server, null);
            return server;
        }

        private static void AssertBoundContext(
            FieldInfo contextField,
            FieldInfo placementField,
            OnlineNetworkServer server,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(server), seedBank) ||
                !ReferenceEquals(placementField.GetValue(server), seedBank))
                throw new InvalidOperationException("SeedBank network and placement contexts were not injected for " + order + ".");
        }
    }
}
