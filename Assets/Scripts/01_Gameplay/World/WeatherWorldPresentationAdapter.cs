using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Keeps camera-owned weather visuals in the camera scene while exposing them to gameplay by capability.
/// </summary>
[DisallowMultipleComponent]
public sealed class WeatherWorldPresentationAdapter : MonoBehaviour, IWeatherWorldPresentation
{
    [SerializeField] private GameObject normalLightning;
    [SerializeField] private SpriteRenderer scrollFog;
    [SerializeField] private ParticleSystem rainParticle;
    [SerializeField] private ParticleSystem snowParticle;
    [SerializeField] private ParticleSystem hailParticle;
    [SerializeField] private Volume volume;

    public GameObject NormalLightning => normalLightning;
    public SpriteRenderer ScrollFog => scrollFog;
    public ParticleSystem RainParticle => rainParticle;
    public ParticleSystem SnowParticle => snowParticle;
    public ParticleSystem HailParticle => hailParticle;
    public Volume Volume => volume;
    public bool IsReady => normalLightning != null && scrollFog != null &&
        rainParticle != null && snowParticle != null && hailParticle != null && volume != null;

    private void OnEnable()
    {
        if (!WeatherWorldPresentationRegistry.Register(this))
        {
            Debug.LogError("A second WeatherWorldPresentationAdapter was enabled. Only one camera weather provider may be active.", this);
            enabled = false;
        }
    }

    private void OnDisable()
    {
        WeatherWorldPresentationRegistry.Unregister(this);
    }

    private void OnDestroy()
    {
        WeatherWorldPresentationRegistry.Unregister(this);
    }
}
