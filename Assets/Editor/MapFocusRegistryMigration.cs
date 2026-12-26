using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Exercises map-focus routing against real map prefab components without
    /// modifying or saving the source prefabs.
    /// </summary>
    public static class MapFocusRegistryMigration
    {
        private sealed class RecordingPresentation : IMapFocusPresentation
        {
            private readonly List<string> events;

            public RecordingPresentation(List<string> events)
            {
                this.events = events;
            }

            public void UpdateFocusedMap(MapBase map)
            {
                if (map == null || MapFocusRegistry.FocusedMap != map)
                    throw new InvalidOperationException(
                        "Map-focus presentation received a map that is not the registry's focused map.");

                events.Add("presentation");
            }
        }

        private sealed class RecordingWorldState : IMapFocusWorldState
        {
            private readonly List<string> events;

            public RecordingWorldState(List<string> events)
            {
                this.events = events;
            }

            public void OnFocusedMapChanged()
            {
                if (MapFocusRegistry.FocusedMap == null)
                    throw new InvalidOperationException(
                        "World-state notification ran without a focused map.");

                events.Add("world");
            }
        }

        public static void ValidateCurrentProject()
        {
            const string frontPrefabPath = "Assets/GameObject/FrontYard.prefab";
            const string backPrefabPath = "Assets/GameObject/BackYard.prefab";
            GameObject frontRoot = null;
            GameObject backRoot = null;
            RecordingPresentation presentation = null;
            RecordingWorldState worldState = null;

            try
            {
                frontRoot = PrefabUtility.LoadPrefabContents(frontPrefabPath);
                backRoot = PrefabUtility.LoadPrefabContents(backPrefabPath);
                MapBase frontMap = frontRoot != null ? frontRoot.GetComponent<MapBase>() : null;
                MapBase backMap = backRoot != null ? backRoot.GetComponent<MapBase>() : null;
                if (frontMap == null || backMap == null)
                    throw new InvalidOperationException(
                        "Map-focus integration could not resolve MapBase on FrontYard and BackYard prefabs.");

                List<string> events = new List<string>();
                presentation = new RecordingPresentation(events);
                worldState = new RecordingWorldState(events);
                MapFocusRegistry.RegisterPresentation(presentation);
                MapFocusRegistry.RegisterWorldState(worldState);

                MapFocusRegistry.SetFocusedMap(frontMap);
                MapFocusRegistry.NotifyTemperatureChanged(backMap);
                if (events.Count != 0)
                    throw new InvalidOperationException(
                        "A temperature update from an unfocused map reached presentation.");

                MapFocusRegistry.NotifyTemperatureChanged(frontMap);
                if (events.Count != 1 || events[0] != "presentation")
                    throw new InvalidOperationException(
                        "A focused-map temperature update did not reach presentation exactly once.");

                events.Clear();
                MapFocusRegistry.NotifyMapFocused(backMap);
                if (MapFocusRegistry.FocusedMap != backMap ||
                    events.Count != 2 ||
                    events[0] != "presentation" ||
                    events[1] != "world")
                {
                    throw new InvalidOperationException(
                        "Map-focus notification did not update the focused map and preserve presentation-before-world ordering.");
                }

                events.Clear();
                MapFocusRegistry.RefreshFocusedMapPresentation();
                if (events.Count != 1 || events[0] != "presentation")
                    throw new InvalidOperationException(
                        "Level-start presentation refresh did not target the focused map exactly once.");

                Debug.Log("[MapFocusRegistryMigration] PASS: focused-map routing, temperature filtering, level-start refresh and presentation/world ordering.");
            }
            finally
            {
                if (presentation != null)
                    MapFocusRegistry.UnregisterPresentation(presentation);
                if (worldState != null)
                    MapFocusRegistry.UnregisterWorldState(worldState);
                MapFocusRegistry.SetFocusedMap(null);

                if (frontRoot != null)
                    PrefabUtility.UnloadPrefabContents(frontRoot);
                if (backRoot != null)
                    PrefabUtility.UnloadPrefabContents(backRoot);
            }
        }
    }
}
