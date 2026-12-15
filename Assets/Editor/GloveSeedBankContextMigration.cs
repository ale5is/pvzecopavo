using System;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class GloveSeedBankContextMigration
    {
        public static void ValidateCurrentProject()
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo contextField = typeof(Glove).GetField("seedBankContext", privateInstance);
            FieldInfo shovelContextField = typeof(Shovel).GetField("seedBankPlacementContext", privateInstance);
            FieldInfo reconnectContextField = typeof(ReConnect).GetField("seedBankPlacementContext", privateInstance);
            MethodInfo gloveAwake = typeof(Glove).GetMethod("Awake", privateInstance);
            MethodInfo gloveOnDestroy = typeof(Glove).GetMethod("OnDestroy", privateInstance);
            MethodInfo shovelAwake = typeof(Shovel).GetMethod("Awake", privateInstance);
            MethodInfo shovelOnDestroy = typeof(Shovel).GetMethod("OnDestroy", privateInstance);
            MethodInfo reconnectAwake = typeof(ReConnect).GetMethod("Awake", privateInstance);
            MethodInfo reconnectOnDestroy = typeof(ReConnect).GetMethod("OnDestroy", privateInstance);
            MethodInfo seedBankAwake = typeof(SeedBank).GetMethod("Awake", privateInstance);
            MethodInfo seedBankOnDestroy = typeof(SeedBank).GetMethod("OnDestroy", privateInstance);

            if (contextField == null || !contextField.IsNotSerialized ||
                shovelContextField == null || !shovelContextField.IsNotSerialized ||
                reconnectContextField == null || !reconnectContextField.IsNotSerialized ||
                gloveAwake == null || gloveOnDestroy == null || shovelAwake == null ||
                shovelOnDestroy == null || reconnectAwake == null || reconnectOnDestroy == null ||
                seedBankAwake == null || seedBankOnDestroy == null ||
                !typeof(IGloveSeedBankContext).IsAssignableFrom(typeof(SeedBank)) ||
                !typeof(ISeedBankCardPlacementCancellationContext).IsAssignableFrom(typeof(SeedBank)))
            {
                throw new InvalidOperationException("Glove/Shovel/SeedBank placement context contract is incomplete.");
            }

            GameObject gloveFirstObject = new GameObject("Glove SeedBank Glove First");
            GameObject shovelFirstObject = new GameObject("Shovel SeedBank Shovel First");
            GameObject reconnectFirstObject = new GameObject("ReConnect SeedBank ReConnect First");
            GameObject bankSecondObject = new GameObject("Glove SeedBank Bank Second");
            GameObject bankFirstObject = new GameObject("Glove SeedBank Bank First");
            GameObject gloveSecondObject = new GameObject("Glove SeedBank Glove Second");
            GameObject shovelSecondObject = new GameObject("Shovel SeedBank Shovel Second");
            GameObject reconnectSecondObject = new GameObject("ReConnect SeedBank ReConnect Second");
            IGloveSeedBankContext previousContext = GloveSeedBankContextRegistry.Current;

            try
            {
                GloveSeedBankContextRegistry.Unregister(previousContext);
                Glove.Instance = null;
                Shovel.Instance = null;
                ReConnect.Instance = null;
                SeedBank.Instance = null;
                Glove gloveFirst = gloveFirstObject.AddComponent<Glove>();
                gloveAwake.Invoke(gloveFirst, null);
                Shovel shovelFirst = shovelFirstObject.AddComponent<Shovel>();
                shovelAwake.Invoke(shovelFirst, null);
                ReConnect reconnectFirst = reconnectFirstObject.AddComponent<ReConnect>();
                reconnectAwake.Invoke(reconnectFirst, null);
                SeedBank bankSecond = bankSecondObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankSecond, null);
                if (!ReferenceEquals(GloveSeedBankContextRegistry.Current, bankSecond))
                    throw new InvalidOperationException("SeedBank did not register the Glove context when it awakened after Glove.");
                AssertBoundContext(contextField, gloveFirst, bankSecond,
                    "Glove Awake before SeedBank Awake");
                AssertBoundShovelContext(shovelContextField, shovelFirst, bankSecond,
                    "Shovel Awake before SeedBank Awake");
                AssertBoundReconnectContext(reconnectContextField, reconnectFirst, bankSecond,
                    "ReConnect Awake before SeedBank Awake");

                seedBankOnDestroy.Invoke(bankSecond, null);
                if (GloveSeedBankContextRegistry.Current != null)
                    throw new InvalidOperationException("SeedBank did not unregister the Glove context on destruction.");
                UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (contextField.GetValue(gloveFirst) != null)
                    throw new InvalidOperationException("Glove retained the destroyed SeedBank context.");
                if (shovelContextField.GetValue(shovelFirst) != null)
                    throw new InvalidOperationException("Shovel retained the destroyed SeedBank placement context.");
                if (reconnectContextField.GetValue(reconnectFirst) != null)
                    throw new InvalidOperationException("ReConnect retained the destroyed SeedBank placement context.");

                gloveOnDestroy.Invoke(gloveFirst, null);
                UnityEngine.Object.DestroyImmediate(gloveFirstObject);
                shovelOnDestroy.Invoke(shovelFirst, null);
                UnityEngine.Object.DestroyImmediate(shovelFirstObject);
                reconnectOnDestroy.Invoke(reconnectFirst, null);
                UnityEngine.Object.DestroyImmediate(reconnectFirstObject);

                Glove.Instance = null;
                Shovel.Instance = null;
                ReConnect.Instance = null;
                SeedBank.Instance = null;
                SeedBank bankFirst = bankFirstObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankFirst, null);
                if (!ReferenceEquals(GloveSeedBankContextRegistry.Current, bankFirst))
                    throw new InvalidOperationException("SeedBank did not register the Glove context before Glove awakened.");
                Glove gloveSecond = gloveSecondObject.AddComponent<Glove>();
                gloveAwake.Invoke(gloveSecond, null);
                Shovel shovelSecond = shovelSecondObject.AddComponent<Shovel>();
                shovelAwake.Invoke(shovelSecond, null);
                ReConnect reconnectSecond = reconnectSecondObject.AddComponent<ReConnect>();
                reconnectAwake.Invoke(reconnectSecond, null);
                AssertBoundContext(contextField, gloveSecond, bankFirst,
                    "SeedBank Awake before Glove Awake");
                AssertBoundShovelContext(shovelContextField, shovelSecond, bankFirst,
                    "SeedBank Awake before Shovel Awake");
                AssertBoundReconnectContext(reconnectContextField, reconnectSecond, bankFirst,
                    "SeedBank Awake before ReConnect Awake");

                seedBankOnDestroy.Invoke(bankFirst, null);
                if (GloveSeedBankContextRegistry.Current != null)
                    throw new InvalidOperationException("SeedBank did not unregister the second Glove context on destruction.");
                UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (contextField.GetValue(gloveSecond) != null)
                    throw new InvalidOperationException("Glove did not unbind the matching SeedBank context.");
                if (shovelContextField.GetValue(shovelSecond) != null)
                    throw new InvalidOperationException("Shovel did not unbind the matching SeedBank placement context.");
                if (reconnectContextField.GetValue(reconnectSecond) != null)
                    throw new InvalidOperationException("ReConnect did not unbind the matching SeedBank placement context.");

                Debug.Log("[GloveSeedBankContextMigration] PASS: Glove/Shovel/ReConnect placement contexts and Glove plant/zombie validation contexts bind in either Awake order and unbind the matching SeedBank.");
            }
            finally
            {
                Glove.Instance = null;
                Shovel.Instance = null;
                ReConnect.Instance = null;
                SeedBank.Instance = null;
                GloveSeedBankContextRegistry.Unregister(GloveSeedBankContextRegistry.Current);
                if (previousContext is UnityEngine.Object previousObject && previousObject == null)
                    previousContext = null;
                if (previousContext != null)
                    GloveSeedBankContextRegistry.Register(previousContext);
                if (gloveFirstObject != null) UnityEngine.Object.DestroyImmediate(gloveFirstObject);
                if (shovelFirstObject != null) UnityEngine.Object.DestroyImmediate(shovelFirstObject);
                if (reconnectFirstObject != null) UnityEngine.Object.DestroyImmediate(reconnectFirstObject);
                if (bankSecondObject != null) UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (bankFirstObject != null) UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (gloveSecondObject != null) UnityEngine.Object.DestroyImmediate(gloveSecondObject);
                if (shovelSecondObject != null) UnityEngine.Object.DestroyImmediate(shovelSecondObject);
                if (reconnectSecondObject != null) UnityEngine.Object.DestroyImmediate(reconnectSecondObject);
            }
        }

        private static void AssertBoundContext(
            FieldInfo contextField,
            Glove glove,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(glove), seedBank))
                throw new InvalidOperationException("SeedBank context was not injected for " + order + ".");
        }

        private static void AssertBoundShovelContext(
            FieldInfo contextField,
            Shovel shovel,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(shovel), seedBank))
                throw new InvalidOperationException("SeedBank placement cancellation context was not injected for " + order + ".");
        }

        private static void AssertBoundReconnectContext(
            FieldInfo contextField,
            ReConnect reconnect,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(reconnect), seedBank))
                throw new InvalidOperationException("SeedBank placement cancellation context was not injected into ReConnect for " + order + ".");
        }
    }
}
