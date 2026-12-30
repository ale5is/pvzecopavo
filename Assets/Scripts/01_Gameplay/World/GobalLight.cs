using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class GobalLight : MonoBehaviour, IGlobalLightContext
{
	public Light2D gobalLight;

	public static GobalLight Instance;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetInstanceForSubsystemRegistration()
	{
		Instance = null;
	}

	bool IGlobalLightContext.LightingNotDark
	{
		get => LightingNotDark;
		set => LightingNotDark = value;
	}

	bool IGlobalLightContext.HasLight => gobalLight != null;

	float IGlobalLightContext.Intensity
	{
		get => gobalLight != null ? gobalLight.intensity : 0f;
		set
		{
			if (gobalLight != null)
				gobalLight.intensity = value;
		}
	}

	public float TimeIntensity;

	public float WeatherIntensity;

	public float ThunderIntensity;

	private Coroutine RainCoroutine;

	private Coroutine ThunderCoroutine;

	public bool LightingNotDark;

	private void Awake()
	{
		Instance = this;
		GlobalLightContextRegistry.Register(this);
	}

	private void OnDestroy()
	{
		GlobalLightContextRegistry.Unregister(this);
		if (Instance == this)
			Instance = null;
	}

	public void ResetAll()
	{
		StopAllCoroutines();
		if (gobalLight != null)
			gobalLight.intensity = 1f;
	}

	private float GetWeatherIntensity()
	{
		if (SkyManager.Instance == null)
			return 0.5f;

		if (SkyManager.Instance.RainScale > 0)
			return 0.5f - SkyManager.Instance.RainScale * 0.05f;
		if (SkyManager.Instance.SnowScale > 0)
			return 0.5f - SkyManager.Instance.SnowScale * 0.02f;
		if (SkyManager.Instance.HailScale > 0)
			return 0.5f - SkyManager.Instance.HailScale * 0.02f;

		return 0.5f;
	}

	private void ResetGobalLight()
	{
		if (gobalLight != null)
			gobalLight.intensity = TimeIntensity + WeatherIntensity + ThunderIntensity;
	}

	public void InitIntensity()
	{
		StopAllCoroutines();
		if (SkyManager.Instance == null || gobalLight == null)
			return;

		int time = SkyManager.Instance.Time;
		if (time > 420 && time < 1020)
		{
			TimeIntensity = 0.2f;
		}
		else if (time > 1140 || time < 300)
		{
			TimeIntensity = 0f;
		}
		WeatherIntensity = GetWeatherIntensity();
		if (SkyManager.Instance.IsThunder)
		{
			ThunderIntensity = 0f;
			if (LightingNotDark)
			{
				ThunderIntensity = 0.2f;
			}
		}
		else
		{
			ThunderIntensity = 0.3f;
		}
		TimeChange();
	}

	public void RainScaleChange(bool fade)
	{
		if (LVManager.Instance != null && LVManager.Instance.InGame && SkyManager.Instance != null)
		{
			if (RainCoroutine != null)
			{
				StopCoroutine(RainCoroutine);
			}
			if (fade)
			{
				RainCoroutine = StartCoroutine(RainFade());
				return;
			}
			WeatherIntensity = GetWeatherIntensity();
			ResetGobalLight();
		}
	}

	private IEnumerator RainFade()
	{
		float goal = GetWeatherIntensity();
		float x = (goal - WeatherIntensity) / 300f;
		for (int i = 0; i < 300; i++)
		{
			yield return new WaitForSeconds(0.1f);
			WeatherIntensity += x;
			ResetGobalLight();
		}
		WeatherIntensity = goal;
		ResetGobalLight();
	}

	public void SnowScaleChange()
	{
		SnowScaleChange(fade: true);
	}

	public void SnowScaleChange(bool fade)
	{
		if (LVManager.Instance == null ||
			!LVManager.Instance.InGame ||
			SkyManager.Instance == null)
		{
			return;
		}

		if (RainCoroutine != null)
			StopCoroutine(RainCoroutine);

		if (fade)
		{
			RainCoroutine = StartCoroutine(SnowFade());
		}
		else
		{
			WeatherIntensity = GetWeatherIntensity();
			ResetGobalLight();
		}
	}

	private IEnumerator SnowFade()
	{
		float goal = GetWeatherIntensity();
		float x = (goal - WeatherIntensity) / 300f;
		for (int i = 0; i < 300; i++)
		{
			yield return new WaitForSeconds(0.1f);
			WeatherIntensity += x;
			ResetGobalLight();
		}
		WeatherIntensity = goal;
		ResetGobalLight();
	}

	public void HailScaleChange(bool fade)
	{
		if (LVManager.Instance != null && LVManager.Instance.InGame && SkyManager.Instance != null)
		{
			if (RainCoroutine != null)
			{
				StopCoroutine(RainCoroutine);
			}
			if (fade)
			{
				RainCoroutine = StartCoroutine(HailFade());
				return;
			}
			WeatherIntensity = GetWeatherIntensity();
			ResetGobalLight();
		}
	}

	private IEnumerator HailFade()
	{
		float goal = GetWeatherIntensity();
		float x = (goal - WeatherIntensity) / 300f;
		for (int i = 0; i < 300; i++)
		{
			yield return new WaitForSeconds(0.1f);
			WeatherIntensity += x;
			ResetGobalLight();
		}
		WeatherIntensity = goal;
		ResetGobalLight();
	}

	public void ThunderChange()
	{
		if (LVManager.Instance != null && LVManager.Instance.InGame && SkyManager.Instance != null)
		{
			if (ThunderCoroutine != null)
			{
				StopCoroutine(ThunderCoroutine);
			}
			ThunderCoroutine = StartCoroutine(ThunderFade());
		}
	}

	private IEnumerator ThunderFade()
	{
		float goal = 0.3f;
		if (SkyManager.Instance.IsThunder)
		{
			goal = 0f;
			if (LightingNotDark)
			{
				goal = 0.2f;
			}
		}
		float x = (goal - ThunderIntensity) / 300f;
		for (int i = 0; i < 300; i++)
		{
			yield return new WaitForSeconds(0.1f);
			ThunderIntensity += x;
			ResetGobalLight();
		}
		ThunderIntensity = goal;
		ResetGobalLight();
	}

	public void TimeChange()
	{
		if (SkyManager.Instance == null || gobalLight == null)
			return;

		int time = SkyManager.Instance.Time;
		if (time >= 300 && time <= 420)
		{
			float num = (float)(time - 300) / 120f;
			TimeIntensity = 0.2f * num;
		}
		if (time >= 1020 && time <= 1140)
		{
			float num2 = (float)(time - 1020) / 120f;
			TimeIntensity = 0.2f - 0.2f * num2;
		}
		ResetGobalLight();
	}
}
