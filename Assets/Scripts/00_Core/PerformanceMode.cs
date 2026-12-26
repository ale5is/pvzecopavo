using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Client-side visual quality switch. Gameplay state and simulation continue
/// unchanged; only particle rendering and explicitly cosmetic animations are
/// reduced. The display resolution and render scale are never modified here.
/// </summary>
public static class PerformanceMode
{
    private struct ParticleState
    {
        public bool emissionEnabled;
        public ParticleSystem.MinMaxCurve rateOverTime;
    }

    private static readonly Dictionary<ParticleSystem, ParticleState> particleStates =
        new Dictionary<ParticleSystem, ParticleState>();

    private static readonly Dictionary<Animator, bool> particleAnimatorStates =
        new Dictionary<Animator, bool>();

    private static readonly List<ParticleSystem> particleScratch =
        new List<ParticleSystem>(8);

    private static bool isApplyingToObject;

    public static bool IsMaximumPerformance { get; private set; }

    public static void SetMaximumPerformance(bool enabled)
    {
        IsMaximumPerformance = enabled;

        if (enabled)
            ApplyToScene();
        else
            RestoreScene();
    }

    public static void RefreshScene()
    {
        if (IsMaximumPerformance)
            ApplyToScene();
    }

    public static void ApplyTo(GameObject root)
    {
        if (!IsMaximumPerformance || root == null)
            return;

        Cloud cloud = root.GetComponent<Cloud>();
        if (cloud != null)
            cloud.SetMaximumPerformance(true);

        JalapenoFire jalapenoFire = root.GetComponent<JalapenoFire>();
        if (jalapenoFire != null)
            jalapenoFire.SetMaximumPerformance(true);

        FirePea firePea = root.GetComponent<FirePea>();
        if (firePea != null)
            firePea.SetMaximumPerformance(true);

        MeltPea meltPea = root.GetComponent<MeltPea>();
        if (meltPea != null)
            meltPea.SetMaximumPerformance(true);

        Cage cage = root.GetComponent<Cage>();
        if (cage != null)
        {
            cage.SetMaximumPerformance(true);
            if (root == null)
                return;
        }

        // Match ApplyToScene for cosmetic effects that return themselves to
        // their pools. Pooled objects are re-enabled after the scene-wide pass,
        // so they must be checked again on every GetObj activation.
        foreach (ArmDropEF armDrop in root.GetComponentsInChildren<ArmDropEF>(true))
        {
            if (armDrop != null)
                armDrop.SetMaximumPerformance(true);
        }

        foreach (EquipDropEF equipDrop in root.GetComponentsInChildren<EquipDropEF>(true))
        {
            if (equipDrop != null)
                equipDrop.SetMaximumPerformance(true);
        }

        foreach (HeadDropEF headDrop in root.GetComponentsInChildren<HeadDropEF>(true))
        {
            if (headDrop != null)
                headDrop.SetMaximumPerformance(true);
        }

        foreach (ZombieHeadParticle zombieHead in root.GetComponentsInChildren<ZombieHeadParticle>(true))
        {
            if (zombieHead != null)
                zombieHead.SetMaximumPerformance(true);
        }

        if (isApplyingToObject)
        {
            // Defensive fallback for an unexpected nested pool request.
            ParticleSystem[] nestedSystems =
                root.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < nestedSystems.Length; i++)
                SuppressParticleSystem(nestedSystems[i]);
        }
        else
        {
            isApplyingToObject = true;
            try
            {
                particleScratch.Clear();
                root.GetComponentsInChildren<ParticleSystem>(true, particleScratch);
                for (int i = 0; i < particleScratch.Count; i++)
                    SuppressParticleSystem(particleScratch[i]);
            }
            finally
            {
                particleScratch.Clear();
                isApplyingToObject = false;
            }
        }
    }

    private static void ApplyToScene()
    {
        // Capture and disable the explicitly cosmetic animators first. If a
        // particle system shares their GameObject, the generic particle pass
        // must not overwrite their original enabled state.
        Cloud[] clouds =
            Object.FindObjectsByType<Cloud>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        for (int i = 0; i < clouds.Length; i++)
            if (clouds[i] != null)
                clouds[i].SetMaximumPerformance(true);

        JalapenoFire[] jalapenoFires =
            Object.FindObjectsByType<JalapenoFire>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        for (int i = 0; i < jalapenoFires.Length; i++)
            if (jalapenoFires[i] != null)
                jalapenoFires[i].SetMaximumPerformance(true);

        FirePea[] firePeas =
            Object.FindObjectsByType<FirePea>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        for (int i = 0; i < firePeas.Length; i++)
            if (firePeas[i] != null)
                firePeas[i].SetMaximumPerformance(true);

        MeltPea[] meltPeas =
            Object.FindObjectsByType<MeltPea>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        for (int i = 0; i < meltPeas.Length; i++)
            if (meltPeas[i] != null)
                meltPeas[i].SetMaximumPerformance(true);

        Cage[] cages =
            Object.FindObjectsByType<Cage>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        for (int i = 0; i < cages.Length; i++)
            if (cages[i] != null)
                cages[i].SetMaximumPerformance(true);

        ArmDropEF[] armDropEffects =
            Object.FindObjectsByType<ArmDropEF>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );
        for (int i = 0; i < armDropEffects.Length; i++)
            if (armDropEffects[i] != null)
                armDropEffects[i].SetMaximumPerformance(true);

        EquipDropEF[] equipDropEffects =
            Object.FindObjectsByType<EquipDropEF>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );
        for (int i = 0; i < equipDropEffects.Length; i++)
            if (equipDropEffects[i] != null)
                equipDropEffects[i].SetMaximumPerformance(true);

        HeadDropEF[] headDropEffects =
            Object.FindObjectsByType<HeadDropEF>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );
        for (int i = 0; i < headDropEffects.Length; i++)
            if (headDropEffects[i] != null)
                headDropEffects[i].SetMaximumPerformance(true);

        ZombieHeadParticle[] zombieHeadEffects =
            Object.FindObjectsByType<ZombieHeadParticle>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );
        for (int i = 0; i < zombieHeadEffects.Length; i++)
            if (zombieHeadEffects[i] != null)
                zombieHeadEffects[i].SetMaximumPerformance(true);

        ParticleSystem[] systems =
            Object.FindObjectsByType<ParticleSystem>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        for (int i = 0; i < systems.Length; i++)
            SuppressParticleSystem(systems[i]);
    }

    private static void SuppressParticleSystem(ParticleSystem system)
    {
        if (system == null)
            return;

        if (!particleStates.ContainsKey(system))
        {
            ParticleSystem.EmissionModule originalEmission = system.emission;
            particleStates.Add(
                system,
                new ParticleState
                {
                    emissionEnabled = originalEmission.enabled,
                    rateOverTime = originalEmission.rateOverTime
                }
            );
        }

        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = new ParticleSystem.MinMaxCurve(0f);
        emission.enabled = false;

        // Never disable an animator owned by a plant, zombie or projectile:
        // those animators can drive attacks, movement and damage timing.
        bool belongsToGameplayObject =
            system.GetComponentInParent<PlantBase>(true) != null ||
            system.GetComponentInParent<ZombieBase>(true) != null ||
            system.GetComponentInParent<BulletBase>(true) != null;

        if (!belongsToGameplayObject)
        {
            Animator particleAnimator = system.GetComponent<Animator>();
            if (particleAnimator != null &&
                !particleAnimatorStates.ContainsKey(particleAnimator))
            {
                particleAnimatorStates.Add(particleAnimator, particleAnimator.enabled);
                particleAnimator.enabled = false;
            }
        }

        // Clear visible particles without firing OnParticleSystemStopped.
        // Some particle callbacks return their GameObject to the pool; stopping a
        // child system could otherwise deactivate a gameplay object that owns it.
        system.Clear(true);
    }

    private static void RestoreScene()
    {
        foreach (KeyValuePair<ParticleSystem, ParticleState> item in particleStates)
        {
            ParticleSystem system = item.Key;
            if (system == null)
                continue;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = item.Value.rateOverTime;
            emission.enabled = item.Value.emissionEnabled;
        }

        particleStates.Clear();

        foreach (KeyValuePair<Animator, bool> item in particleAnimatorStates)
            if (item.Key != null)
                item.Key.enabled = item.Value;

        particleAnimatorStates.Clear();

        Cloud[] clouds =
            Object.FindObjectsByType<Cloud>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        for (int i = 0; i < clouds.Length; i++)
            if (clouds[i] != null)
                clouds[i].SetMaximumPerformance(false);

        JalapenoFire[] jalapenoFires =
            Object.FindObjectsByType<JalapenoFire>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        for (int i = 0; i < jalapenoFires.Length; i++)
            if (jalapenoFires[i] != null)
                jalapenoFires[i].SetMaximumPerformance(false);

        FirePea[] firePeas =
            Object.FindObjectsByType<FirePea>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        for (int i = 0; i < firePeas.Length; i++)
            if (firePeas[i] != null)
                firePeas[i].SetMaximumPerformance(false);

        MeltPea[] meltPeas =
            Object.FindObjectsByType<MeltPea>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        for (int i = 0; i < meltPeas.Length; i++)
            if (meltPeas[i] != null)
                meltPeas[i].SetMaximumPerformance(false);

        if (SkyManager.Instance != null)
            SkyManager.Instance.RefreshPerformanceWeatherParticles();
    }
}
