using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Owns the active world effects and applies their gameplay consequences.
/// This component lives on its own active root in GameplayWorld, separate from the Managers composition root and all presentation panels.
/// </summary>
[DisallowMultipleComponent]
public sealed class GlobalEffectStateService : MonoBehaviour, IGlobalEffectState, IGlobalEffectStateUpdater
{
    [SerializeField] private List<GobalEffect> activeEffects = new List<GobalEffect>();
    [SerializeField] private PlantManager plantManager;
    [SerializeField] private ZombieManager zombieManager;

    public IReadOnlyList<GobalEffect> ActiveEffects => activeEffects;

    private void Awake()
    {
        if (activeEffects == null)
            activeEffects = new List<GobalEffect>();
    }

    private void OnEnable()
    {
        if (!GlobalEffectStateRegistry.Register(this))
        {
            Debug.LogError("A second GlobalEffectStateService was enabled. Only one world effect-state owner may be active.", this);
            enabled = false;
        }
    }

    private void OnDisable()
    {
        GlobalEffectStateRegistry.Unregister(this);
    }

    private void OnDestroy()
    {
        GlobalEffectStateRegistry.Unregister(this);
    }

    public bool IsHaveThisEff(GobalEffect effect)
    {
        return activeEffects != null && activeEffects.Contains(effect);
    }

    public void RefreshFromWeather(IWeatherStateProvider weatherState)
    {
        if (weatherState == null || !weatherState.TryGetCurrentTemperature(out float temperature))
            return;

        ApplyWeatherConditions(
            weatherState.RainScale,
            weatherState.SnowScale,
            weatherState.Time,
            temperature);
    }

    /// <summary>
    /// Applies sampled weather/world conditions. Keeping this boundary deterministic allows
    /// the state transitions and their presentation notifications to be tested without a live map.
    /// </summary>
    public bool ApplyWeatherConditions(int rainScale, int snowScale, int time, float temperature)
    {
        if (activeEffects == null)
            activeEffects = new List<GobalEffect>();

        bool changed = false;
        changed |= SetEffect(GobalEffect.RainCool, rainScale > 0 && temperature > 10f && temperature < 20f);
        changed |= SetEffect(GobalEffect.SunTypeIncrease, rainScale < 4 && snowScale < 4 && time > 660 && time < 840);
        changed |= SetEffect(GobalEffect.MoonTypeIncrease, rainScale < 4 && snowScale < 4 && (time > 1380 || time < 120));
        changed |= SetEffect(GobalEffect.ZombieHotRestless, temperature > 30f);

        if (changed)
            GlobalEffectStateRegistry.NotifyStateChanged(this);
        return changed;
    }

    private bool SetEffect(GobalEffect effect, bool shouldBeActive)
    {
        bool isActive = activeEffects.Contains(effect);
        if (isActive == shouldBeActive)
            return false;

        if (shouldBeActive)
            activeEffects.Add(effect);
        else
            activeEffects.Remove(effect);

        ResetSpeedRate(effect);
        return true;
    }

    private void ResetSpeedRate(GobalEffect effect)
    {
        if (effect == GobalEffect.RainCool && plantManager != null)
            plantManager.ResetAllSpeedRate();

        if (effect == GobalEffect.ZombieHotRestless && zombieManager != null)
            zombieManager.ResetAllSpeedRate();
    }
}
