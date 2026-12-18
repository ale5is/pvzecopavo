using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Camera-owned weather visuals consumed by world weather gameplay.
/// </summary>
public interface IWeatherWorldPresentation
{
    GameObject NormalLightning { get; }
    SpriteRenderer ScrollFog { get; }
    ParticleSystem RainParticle { get; }
    ParticleSystem SnowParticle { get; }
    ParticleSystem HailParticle { get; }
    Volume Volume { get; }
    bool IsReady { get; }
}
