using UnityEngine;

/// <summary>Resolves music and weather clips from AudioConf without owning playback or source state.</summary>
public static class AudioClipCatalog
{
    public static AudioClip GetMusic(AudioConf config, BgmType type)
    {
        if (config == null)
            return null;

        switch (type)
        {
            case BgmType.Nor: return config.Nor;
            case BgmType.GrassWalk: return config.GrassWalk;
            case BgmType.MoonGrains: return config.MoonGrains;
            case BgmType.WateryGraves: return config.WateryGraves;
            case BgmType.RigorMormist: return config.RigorMormist;
            case BgmType.GrazeTheRoof: return config.GrazeTheRoof;
            case BgmType.SwampDay: return config.SwampDay;
            case BgmType.SwampNight: return config.SwampNight;
            case BgmType.BrainiacManiac: return config.BrainiacManiac;
            case BgmType.Loonboon: return config.Loonboon;
            case BgmType.UltimateBattle: return config.UltimateBattle;
            case BgmType.ZenGarden: return config.ZenGarden;
            case BgmType.Cerebrawl: return config.Cerebrawl;
            case BgmType.ChooseYourSeeds: return config.ChooseYourSeeds;
            case BgmType.NightChooseSeeds: return config.NightChooseSeeds;
            default: return null;
        }
    }

    public static AudioClip GetRain(AudioConf config, int scale)
    {
        if (config == null)
            return null;
        return scale <= 4 ? config.Rain1 : scale > 7 ? config.Rain3 : config.Rain2;
    }

    public static AudioClip GetHail(AudioConf config, int scale)
    {
        if (config == null)
            return null;
        return scale > 6 ? config.BigHail : config.SmallHail;
    }

    public static AudioClip GetWind(AudioConf config, int scale)
    {
        if (config == null)
            return null;
        return scale >= 3 ? config.BigWind : config.SmallWind;
    }
}
