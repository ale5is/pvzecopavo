using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class GobalEffManager : MonoBehaviour, IGlobalEffectPresentation
{
	public static GobalEffManager Instance;

	private IGlobalEffectView view;
	private IReadOnlyList<Image> EffImages => view != null ? view.EffImages : null;

	private void Awake()
	{
		Instance = this;
		IGlobalEffectView[] views = GetComponents<MonoBehaviour>()
			.OfType<IGlobalEffectView>().ToArray();
		if (views.Length != 1)
		{
			Debug.LogError("[GobalEffManager] Expected exactly one same-object global-effect view provider.", this);
		}
		else
		{
			view = views[0];
		}
		ClearIcons();
	}

	private void OnEnable()
	{
		GlobalEffectStateRegistry.StateChanged += RefreshPresentation;
		RefreshPresentation();
	}

	private void OnDisable()
	{
		GlobalEffectStateRegistry.StateChanged -= RefreshPresentation;
		ClearIcons();
	}

	private void OnDestroy()
	{
		GlobalEffectStateRegistry.StateChanged -= RefreshPresentation;
		if (Instance == this)
			Instance = null;
	}

	public bool IsHaveThisEff(GobalEffect effect)
	{
		return GlobalEffectStateRegistry.IsActive(effect);
	}

	public void RefreshEffect(IWeatherStateProvider weatherState)
	{
		GlobalEffectStateRegistry.RefreshFromWeather(weatherState);
	}

	public void RefreshPresentation()
	{
		ClearIcons();
		IGlobalEffectState state = GlobalEffectStateRegistry.Current;
		if (EffImages == null || state == null || state.ActiveEffects == null)
			return;

		IReadOnlyList<GobalEffect> activeEffects = state.ActiveEffects;
		for (int i = 0; i < activeEffects.Count && i < EffImages.Count; i++)
		{
			if (EffImages[i] == null)
				continue;

			EffImages[i].sprite = GetEffIcon(activeEffects[i]);
			EffImages[i].color = Color.white;
		}
	}

	private void ClearIcons()
	{
		if (EffImages == null)
			return;

		for (int i = 0; i < EffImages.Count; i++)
		{
			if (EffImages[i] != null)
				EffImages[i].color = new Color(1f, 1f, 1f, 0f);
		}
	}

	private Sprite GetEffIcon(GobalEffect effect)
	{
		if (NormalSprite.Instance == null)
			return null;

		Sprite result = null;
		switch (effect)
		{
		case GobalEffect.RainCool:
			result = NormalSprite.Instance.RainCool;
			break;
		case GobalEffect.SunTypeIncrease:
			result = NormalSprite.Instance.SunTypeIncrease;
			break;
		case GobalEffect.MoonTypeIncrease:
			result = NormalSprite.Instance.MoonTypeIncrease;
			break;
		case GobalEffect.ZombieHotRestless:
			result = NormalSprite.Instance.ZombieHotRestless;
			break;
		}
		return result;
	}
}
