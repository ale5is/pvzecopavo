using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class GlobalLightContextMigration
    {
        public static void ValidateCurrentProject()
        {
            Type skyManagerType = typeof(SkyManager);
            if (skyManagerType.GetField("gobalLight", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null)
                throw new InvalidOperationException("SkyManager still owns a serialized GobalLight reference.");

            if (!typeof(IGlobalLightContext).IsAssignableFrom(typeof(GobalLight)))
                throw new InvalidOperationException("GobalLight does not implement IGlobalLightContext.");

            string scenePath = "Assets/Scenes/GameplayWorld.unity";
            string scene = File.ReadAllText(scenePath);
            const string skyManagerGuid = "9cc84f2eaa7700f6eabf17343878d242";
            int scriptIndex = scene.IndexOf("guid: " + skyManagerGuid, StringComparison.Ordinal);
            if (scriptIndex < 0)
                throw new InvalidOperationException("SkyManager component was not found in GameplayWorld.");
            int blockStart = scene.LastIndexOf("--- !u!", scriptIndex, StringComparison.Ordinal);
            int blockEnd = scene.IndexOf("--- !u!", scriptIndex, StringComparison.Ordinal);
            if (blockStart < 0)
                throw new InvalidOperationException("Could not locate the SkyManager serialized component block.");
            if (blockEnd < 0)
                blockEnd = scene.Length;
            string skyManagerBlock = scene.Substring(blockStart, blockEnd - blockStart);
            if (skyManagerBlock.Contains("gobalLight:"))
                throw new InvalidOperationException("GameplayWorld still serializes a direct SkyManager.gobalLight binding.");

            IGlobalLightContext previousContext = GlobalLightContextRegistry.Current;
            GobalLight previousInstance = GobalLight.Instance;
            GameObject firstObject = new GameObject("GlobalLight Context First");
            GameObject secondObject = new GameObject("GlobalLight Context Second");
            MethodInfo awake = typeof(GobalLight).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo onDestroy = typeof(GobalLight).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic);
            if (awake == null || onDestroy == null)
                throw new InvalidOperationException("GobalLight lifecycle hooks could not be located.");

            try
            {
                GlobalLightContextRegistry.Unregister(previousContext);
                GobalLight first = firstObject.AddComponent<GobalLight>();
                awake.Invoke(first, null);
                if (!ReferenceEquals(GlobalLightContextRegistry.Current, first))
                    throw new InvalidOperationException("GobalLight did not register its context during Awake.");

                GobalLight second = secondObject.AddComponent<GobalLight>();
                awake.Invoke(second, null);
                if (!ReferenceEquals(GlobalLightContextRegistry.Current, second))
                    throw new InvalidOperationException("A replacement GobalLight did not become the current context.");

                onDestroy.Invoke(first, null);
                UnityEngine.Object.DestroyImmediate(firstObject);
                firstObject = null;
                if (!ReferenceEquals(GlobalLightContextRegistry.Current, second))
                    throw new InvalidOperationException("Destroying a stale GobalLight cleared the replacement context.");

                onDestroy.Invoke(second, null);
                UnityEngine.Object.DestroyImmediate(secondObject);
                secondObject = null;
                if (GlobalLightContextRegistry.Current != null)
                    throw new InvalidOperationException("Destroying the current GobalLight did not clear its context.");

                if (GobalLight.Instance != null)
                    throw new InvalidOperationException("Destroying the current GobalLight did not clear its legacy singleton.");
            }
            finally
            {
                if (firstObject != null)
                    UnityEngine.Object.DestroyImmediate(firstObject);
                if (secondObject != null)
                    UnityEngine.Object.DestroyImmediate(secondObject);

                GlobalLightContextRegistry.Unregister(GlobalLightContextRegistry.Current);
                if (previousContext is UnityEngine.Object previousObject && previousObject == null)
                    previousContext = null;
                if (previousContext != null)
                    GlobalLightContextRegistry.Register(previousContext);

                FieldInfo instanceField = typeof(GobalLight).GetField("Instance",
                    BindingFlags.Public | BindingFlags.Static);
                instanceField?.SetValue(null, previousInstance);
            }

            Debug.Log("[PvZ Audit] GlobalLightContextMigration: PASS");
        }
    }
}
