using System.Collections.Generic;
using System.Linq;
using SaveClass;
using UnityEngine;
using UnityEngine.UI;

public partial class CreatePanel
{

	public void RefreshNormalPage()
	{
		if (NormalSprite.Instance == null ||
			NormalPageBoxList == null ||
			NormalPageBoxList.Count < 8 ||
			PlayerManager.Instance == null ||
			seedBankCommandContext == null ||
			PlantManager.Instance == null ||
			ZombieManager.Instance == null ||
			LVManager.Instance == null ||
			LvItemManager.Instance == null)
		{
			Debug.LogWarning("[CreatePanel] Normal control page is missing required managers or checkbox images.");
			return;
		}

		for (int i = 0; i < 8; i++)
		{
			if (NormalPageBoxList[i] == null)
				return;
		}

		if (PlayerManager.Instance.SunInfinite)
		{
			NormalPageBoxList[0].sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			NormalPageBoxList[0].sprite = NormalSprite.Instance.CheckBox2;
		}
		if (seedBankCommandContext.IsNoCooldown)
		{
			NormalPageBoxList[1].sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			NormalPageBoxList[1].sprite = NormalSprite.Instance.CheckBox2;
		}
		if (PlantManager.Instance.PlantDontSleep)
		{
			NormalPageBoxList[2].sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			NormalPageBoxList[2].sprite = NormalSprite.Instance.CheckBox2;
		}
		if (PlantManager.Instance.PlantInvincible)
		{
			NormalPageBoxList[3].sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			NormalPageBoxList[3].sprite = NormalSprite.Instance.CheckBox2;
		}
		if (ZombieManager.Instance.ZombieInvincible)
		{
			NormalPageBoxList[4].sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			NormalPageBoxList[4].sprite = NormalSprite.Instance.CheckBox2;
		}
		if (LVManager.Instance.StopSpawn)
		{
			NormalPageBoxList[5].sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			NormalPageBoxList[5].sprite = NormalSprite.Instance.CheckBox2;
		}
		if (ZombieManager.Instance.ZombieDontMove)
		{
			NormalPageBoxList[6].sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			NormalPageBoxList[6].sprite = NormalSprite.Instance.CheckBox2;
		}
		if (LvItemManager.Instance.VaseAlwaysLight)
		{
			NormalPageBoxList[7].sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			NormalPageBoxList[7].sprite = NormalSprite.Instance.CheckBox2;
		}
	}

	public void SunInfiniteBtnEvent()
	{
		BtnSound();
		if (PlayerManager.Instance == null) return;
				PlayerManager.Instance.SunInfinite = !PlayerManager.Instance.SunInfinite;
				SendEditorCommandIfServer();
				SetNormalCheckbox(0, PlayerManager.Instance.SunInfinite);
	}

	public void CDInfiniteBtnEvent()
	{
		BtnSound();
		if (seedBankCommandContext == null)
			return;

		seedBankCommandContext.IsNoCooldown = !seedBankCommandContext.IsNoCooldown;
		SendEditorCommandIfServer();
		SetNormalCheckbox(1, seedBankCommandContext.IsNoCooldown);
	}

	public void PlantDontSleepBtnEvent()
	{
		BtnSound();
		if (PlantManager.Instance == null) return;
				PlantManager.Instance.PlantDontSleep = !PlantManager.Instance.PlantDontSleep;
				SetNormalCheckbox(2, PlantManager.Instance.PlantDontSleep);
	}

	public void PlantInvincibleBtnEvent()
	{
		BtnSound();
		if (PlantManager.Instance == null) return;
				PlantManager.Instance.PlantInvincible = !PlantManager.Instance.PlantInvincible;
				SendEditorCommandIfServer();
				SetNormalCheckbox(3, PlantManager.Instance.PlantInvincible);
	}

	public void ZombieInvincibleBtnEvent()
	{
		BtnSound();
		if (ZombieManager.Instance == null) return;
				ZombieManager.Instance.ZombieInvincible = !ZombieManager.Instance.ZombieInvincible;
				SendEditorCommandIfServer();
				SetNormalCheckbox(4, ZombieManager.Instance.ZombieInvincible);
	}

	public void StopSpawnBtnEvent()
	{
		BtnSound();
		if (LVManager.Instance == null) return;
				LVManager.Instance.StopSpawn = !LVManager.Instance.StopSpawn;
				SetNormalCheckbox(5, LVManager.Instance.StopSpawn);
	}

	public void ZombieMoveBtnEvent()
	{
		BtnSound();
		if (ZombieManager.Instance == null) return;
				ZombieManager.Instance.ZombieDontMove = !ZombieManager.Instance.ZombieDontMove;
				SendEditorCommandIfServer();
				SetNormalCheckbox(6, ZombieManager.Instance.ZombieDontMove);
	}

	public void VaseXRayBtnEvent()
	{
		BtnSound();
		if (LvItemManager.Instance == null) return;
				LvItemManager.Instance.VaseAlwaysLight = !LvItemManager.Instance.VaseAlwaysLight;
				SendEditorCommandIfServer();
				SetNormalCheckbox(7, LvItemManager.Instance.VaseAlwaysLight);
	}

	public void TimeSetDay()
	{
		BtnSound();
		if (SkyManager.Instance != null) SkyManager.Instance.DirectSetTime(360);
	}

	public void TimeSetNoon()
	{
		BtnSound();
		if (SkyManager.Instance != null) SkyManager.Instance.DirectSetTime(720);
	}

	public void TimeSetNight()
	{
		BtnSound();
		if (SkyManager.Instance != null) SkyManager.Instance.DirectSetTime(1080);
	}

	public void TimeSetMidnight()
	{
		BtnSound();
		if (SkyManager.Instance != null) SkyManager.Instance.DirectSetTime(0);
	}

	public void ChangeStopTime()
	{
		BtnSound();
		if (SkyManager.Instance == null)
			return;

		SkyManager.Instance.DayLightCycle = !SkyManager.Instance.DayLightCycle;
		SendEditorCommandIfServer();

		if (StopTimeBox != null && NormalSprite.Instance != null)
		{
			StopTimeBox.sprite = SkyManager.Instance.DayLightCycle
				? NormalSprite.Instance.CheckBoxYes2
				: NormalSprite.Instance.CheckBox2;
		}
	}

	public void RefreshDayCycle()
	{
		if (SkyManager.Instance == null || StopTimeBox == null || NormalSprite.Instance == null)
			return;

		if (SkyManager.Instance.DayLightCycle)
		{
			StopTimeBox.sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			StopTimeBox.sprite = NormalSprite.Instance.CheckBox2;
		}
	}

	public void NopeBoxEvent()
	{
		BtnSound();
		RefreshWeatherBox(WeatherType.Clear);
	}

	public void RainBoxEvent()
	{
		BtnSound();
		RefreshWeatherBox(WeatherType.Rain);
	}

	public void SnowBoxEvent()
	{
		BtnSound();
		RefreshWeatherBox(WeatherType.Snow);
	}

	public void HailBoxEvent()
	{
		BtnSound();
		RefreshWeatherBox(WeatherType.Hail);
	}

	public void ThunderBoxEvent()
	{
		BtnSound();
		RefreshWeatherBox(WeatherType.Thunder);
	}

	public void WeatherScaleChange()
	{
		if (WeatherSlider == null || WeatherScaleText == null)
			return;
		if (WeatherSlider.value == 0f)
		{
			WeatherScaleText.text = "小";
		}
		else if (WeatherSlider.value == 1f)
		{
			WeatherScaleText.text = "中";
		}
		else if (WeatherSlider.value == 2f)
		{
			WeatherScaleText.text = "大";
		}
	}

	public void ConfirmWeather()
	{
		BtnSound();
		if (WeatherSlider == null || SkyManager.Instance == null)
			return;

		int scale = 0;
		if (WeatherSlider.value == 0f)
		{
			scale = 4;
		}
		else if (WeatherSlider.value == 1f)
		{
			scale = 7;
		}
		else if (WeatherSlider.value == 2f)
		{
			scale = 10;
		}
		switch (SelectedWeather)
		{
		case WeatherType.Clear:
			SkyManager.Instance.ClearAllWeather(isDirect: false);
			break;
		case WeatherType.Rain:
			SkyManager.Instance.SetRainScale(scale, isDirect: false);
			break;
		case WeatherType.Thunder:
			SkyManager.Instance.SetRainScale(10, isDirect: false);
			SkyManager.Instance.IsThunder = true;
			break;
		case WeatherType.Snow:
			SkyManager.Instance.SetSnowScale(scale, isDirect: false);
			break;
		case WeatherType.Hail:
			SkyManager.Instance.SetHailScale(scale, isDirect: false);
			break;
		case WeatherType.Wind:
			break;
		}
	}

	public void WindScaleChange()
	{
		if (WindSlider == null || SkyManager.Instance == null)
			return;
		if (WindScaleText != null)
			WindScaleText.text = WindSlider.value.ToString();
		SkyManager.Instance.SetWindScale((int)WindSlider.value);
	}

	private void RefreshWeatherBox(WeatherType type)
	{
		SelectedWeather = type;
		if (NormalSprite.Instance == null || WeatherBoxList == null || WeatherBoxList.Count < 5)
			return;
		for (int i = 0; i < WeatherBoxList.Count; i++)
		{
			if (WeatherBoxList[i] != null)
				WeatherBoxList[i].sprite = NormalSprite.Instance.CheckBox2;
		}
		switch (SelectedWeather)
		{
		case WeatherType.Clear:
			if (WeatherBoxList[0] != null) WeatherBoxList[0].sprite = NormalSprite.Instance.CheckBoxYes2;
			break;
		case WeatherType.Rain:
			if (WeatherBoxList[1] != null) WeatherBoxList[1].sprite = NormalSprite.Instance.CheckBoxYes2;
			break;
		case WeatherType.Thunder:
			if (WeatherBoxList[4] != null) WeatherBoxList[4].sprite = NormalSprite.Instance.CheckBoxYes2;
			break;
		case WeatherType.Snow:
			if (WeatherBoxList[2] != null) WeatherBoxList[2].sprite = NormalSprite.Instance.CheckBoxYes2;
			break;
		case WeatherType.Hail:
			if (WeatherBoxList[3] != null) WeatherBoxList[3].sprite = NormalSprite.Instance.CheckBoxYes2;
			break;
		case WeatherType.Wind:
			break;
		}
	}
}
