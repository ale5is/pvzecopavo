using UnityEngine;

/// <summary>Pure temperature contribution, target and per-tick transition rules for maps.</summary>
public static class MapTemperaturePolicy
{
    public struct Targets
    {
        public readonly float Manmade;
        public readonly float Target;

        public Targets(float manmade, float target)
        {
            Manmade = manmade;
            Target = target;
        }
    }

    public static Targets CalculateTargets(float fadeTemperature, float entityTemperature, float natureTemperature)
    {
        float manmadeTemperature =
            CalculateContribution(fadeTemperature, true) +
            CalculateContribution(entityTemperature, false);

        float targetTemperature = manmadeTemperature + natureTemperature;
        if (targetTemperature > 30f)
        {
            float difference = natureTemperature - 30f;
            if (difference < 0f)
            {
                float adjustedManmade = manmadeTemperature + difference;
                targetTemperature = adjustedManmade * 0.6f + natureTemperature;
            }
        }
        else if (targetTemperature < -30f)
        {
            float difference = natureTemperature + 30f;
            if (difference > 0f)
            {
                float adjustedManmade = manmadeTemperature + difference;
                targetTemperature = adjustedManmade * 0.6f + natureTemperature;
            }
        }

        return new Targets(manmadeTemperature, targetTemperature);
    }

    public static float CalculateContribution(float temperature, bool fade)
    {
        float absolute = Mathf.Abs(temperature);
        float tens = absolute / 10f;
        float remainder = absolute % 10f;
        float value;

        if (tens >= 3f)
            value = 17f;
        else if (tens >= 2f)
            value = 15f + remainder / 5f;
        else if (tens >= 1f)
            value = 10f + (fade ? remainder / 2f : remainder);
        else
            value = fade ? remainder : remainder / 2f;

        return temperature < 0f ? -value : value;
    }

    public static float MoveTowardsTarget(float currentTemperature, float targetTemperature)
    {
        float difference = targetTemperature - currentTemperature;
        if (difference == 0f)
            return currentTemperature;

        if (Mathf.Abs(difference) < 0.2f)
            return targetTemperature;

        if (difference > 0f && difference < 2f)
            difference = 2f;
        else if (difference < 0f && difference > -2f)
            difference = -2f;

        return currentTemperature + difference / 20f;
    }

    public static float AdvanceFade(float currentTemperature, float fadeTemperature)
    {
        float fadeAmount = fadeTemperature > 0f
            ? 2f - (currentTemperature + 50f) / 50f
            : (currentTemperature + 50f) / 50f;

        fadeAmount = Mathf.Clamp(fadeAmount, 0.2f, 1.8f);
        if (fadeTemperature > 0f)
            fadeAmount *= -1f;

        return fadeTemperature + fadeAmount;
    }
}
