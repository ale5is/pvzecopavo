using System;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class ChatInputSeedBankCommandContextMigration
    {
        public static void ValidateCurrentProject()
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo contextField = typeof(ChatInput).GetField("seedBankCommandContext", privateInstance);
            MethodInfo chatAwake = typeof(ChatInput).GetMethod("Awake", privateInstance);
            MethodInfo seedBankAwake = typeof(SeedBank).GetMethod("Awake", privateInstance);
            MethodInfo seedBankOnDestroy = typeof(SeedBank).GetMethod("OnDestroy", privateInstance);

            if (contextField == null || !contextField.IsNotSerialized || chatAwake == null ||
                seedBankAwake == null || seedBankOnDestroy == null ||
                !typeof(ISeedBankCommandContext).IsAssignableFrom(typeof(SeedBank)))
                throw new InvalidOperationException("ChatInput/SeedBank command context contract is incomplete.");

            GameObject chatFirstObject = new GameObject("ChatInput SeedBank Chat First");
            GameObject bankSecondObject = new GameObject("ChatInput SeedBank Bank Second");
            GameObject bankFirstObject = new GameObject("ChatInput SeedBank Bank First");
            GameObject chatSecondObject = new GameObject("ChatInput SeedBank Chat Second");
            ISeedBankCommandContext previousContext = SeedBankCommandContextRegistry.Current;

            try
            {
                SeedBankCommandContextRegistry.Unregister(previousContext);
                ChatInput.Instance = null;
                SeedBank.Instance = null;
                ChatInput chatFirst = chatFirstObject.AddComponent<ChatInput>();
                chatAwake.Invoke(chatFirst, null);
                SeedBank bankSecond = bankSecondObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankSecond, null);
                if (!ReferenceEquals(SeedBankCommandContextRegistry.Current, bankSecond))
                    throw new InvalidOperationException("SeedBank did not register the ChatInput command context.");
                AssertBoundContext(contextField, chatFirst, bankSecond,
                    "ChatInput Awake before SeedBank Awake");

                seedBankOnDestroy.Invoke(bankSecond, null);
                if (contextField.GetValue(chatFirst) != null)
                    throw new InvalidOperationException("ChatInput retained the destroyed SeedBank command context.");

                UnityEngine.Object.DestroyImmediate(bankSecondObject);
                UnityEngine.Object.DestroyImmediate(chatFirstObject);

                SeedBank bankFirst = bankFirstObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankFirst, null);
                ChatInput chatSecond = chatSecondObject.AddComponent<ChatInput>();
                chatAwake.Invoke(chatSecond, null);
                if (!ReferenceEquals(SeedBankCommandContextRegistry.Current, bankFirst))
                    throw new InvalidOperationException("ChatInput Awake changed the current SeedBank command context.");
                AssertBoundContext(contextField, chatSecond, bankFirst,
                    "SeedBank Awake before ChatInput Awake");

                seedBankOnDestroy.Invoke(bankFirst, null);
                if (contextField.GetValue(chatSecond) != null)
                    throw new InvalidOperationException("ChatInput did not unbind the matching SeedBank command context.");

                Debug.Log("[ChatInputSeedBankCommandContextMigration] PASS: command context binds in either Awake order and unbinds the matching SeedBank.");
            }
            finally
            {
                ChatInput.Instance = null;
                SeedBank.Instance = null;
                SeedBankCommandContextRegistry.Unregister(SeedBankCommandContextRegistry.Current);
                if (previousContext is UnityEngine.Object previousObject && previousObject == null)
                    previousContext = null;
                if (previousContext != null)
                    SeedBankCommandContextRegistry.Register(previousContext);
                if (bankSecondObject != null) UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (chatFirstObject != null) UnityEngine.Object.DestroyImmediate(chatFirstObject);
                if (bankFirstObject != null) UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (chatSecondObject != null) UnityEngine.Object.DestroyImmediate(chatSecondObject);
            }
        }

        private static void AssertBoundContext(
            FieldInfo contextField,
            ChatInput chat,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(chat), seedBank))
                throw new InvalidOperationException("SeedBank command context was not injected for " + order + ".");
        }
    }
}
