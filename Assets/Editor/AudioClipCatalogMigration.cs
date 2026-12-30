using System;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class AudioClipCatalogMigration
    {
        public static void ValidateCurrentProject()
        {
            AudioConf config = ScriptableObject.CreateInstance<AudioConf>();
            AudioClip[] clips = new AudioClip[22];
            try
            {
                for (int i = 0; i < clips.Length; i++)
                    clips[i] = AudioClip.Create("AudioCatalogAudit" + i, 1, 1, 44100, false);

                config.Nor = clips[0];
                config.GrassWalk = clips[1];
                config.MoonGrains = clips[2];
                config.WateryGraves = clips[3];
                config.RigorMormist = clips[4];
                config.GrazeTheRoof = clips[5];
                config.SwampDay = clips[6];
                config.SwampNight = clips[7];
                config.BrainiacManiac = clips[8];
                config.Loonboon = clips[9];
                config.UltimateBattle = clips[10];
                config.ZenGarden = clips[11];
                config.Cerebrawl = clips[12];
                config.ChooseYourSeeds = clips[13];
                config.NightChooseSeeds = clips[14];
                config.Rain1 = clips[15];
                config.Rain2 = clips[16];
                config.Rain3 = clips[17];
                config.SmallHail = clips[18];
                config.BigHail = clips[19];
                config.SmallWind = clips[20];
                config.BigWind = clips[21];

                BgmType[] musicTypes =
                {
                    BgmType.Nor, BgmType.GrassWalk, BgmType.MoonGrains, BgmType.WateryGraves,
                    BgmType.RigorMormist, BgmType.GrazeTheRoof, BgmType.SwampDay, BgmType.SwampNight,
                    BgmType.BrainiacManiac, BgmType.Loonboon, BgmType.UltimateBattle, BgmType.ZenGarden,
                    BgmType.Cerebrawl, BgmType.ChooseYourSeeds, BgmType.NightChooseSeeds
                };
                for (int i = 0; i < musicTypes.Length; i++)
                {
                    if (AudioClipCatalog.GetMusic(config, musicTypes[i]) != clips[i])
                        throw new InvalidOperationException("Music clip mapping changed for " + musicTypes[i] + ".");
                }

                if (AudioClipCatalog.GetMusic(config, BgmType.Nope) != null ||
                    AudioClipCatalog.GetMusic(config, (BgmType)999) != null ||
                    AudioClipCatalog.GetMusic(null, BgmType.Nor) != null)
                    throw new InvalidOperationException("Missing/unknown music types must resolve to null.");

                AssertClip(AudioClipCatalog.GetRain(config, 4), clips[15], "rain scale 4");
                AssertClip(AudioClipCatalog.GetRain(config, 5), clips[16], "rain scale 5");
                AssertClip(AudioClipCatalog.GetRain(config, 7), clips[16], "rain scale 7");
                AssertClip(AudioClipCatalog.GetRain(config, 8), clips[17], "rain scale 8");
                AssertClip(AudioClipCatalog.GetHail(config, 6), clips[18], "hail scale 6");
                AssertClip(AudioClipCatalog.GetHail(config, 7), clips[19], "hail scale 7");
                AssertClip(AudioClipCatalog.GetWind(config, 2), clips[20], "wind scale 2");
                AssertClip(AudioClipCatalog.GetWind(config, 3), clips[21], "wind scale 3");
                if (AudioClipCatalog.GetRain(null, 5) != null ||
                    AudioClipCatalog.GetHail(null, 5) != null || AudioClipCatalog.GetWind(null, 5) != null)
                    throw new InvalidOperationException("Weather audio lookups must tolerate a missing AudioConf.");

                Debug.Log("[AudioClipCatalogMigration] PASS: 15 BGM tracks, rain/hail/wind thresholds and null fallbacks are preserved.");
            }
            finally
            {
                foreach (AudioClip clip in clips)
                {
                    if (clip != null)
                        UnityEngine.Object.DestroyImmediate(clip);
                }
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        private static void AssertClip(AudioClip actual, AudioClip expected, string label)
        {
            if (actual != expected)
                throw new InvalidOperationException("Audio clip catalog mapping changed for " + label + ".");
        }
    }
}
