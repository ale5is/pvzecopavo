using System.Collections.Generic;
using System.Linq;
using SaveClass;
using UnityEngine;
using UnityEngine.UI;

public partial class CreatePanel
{

	public void ChangeHp(PlantBase plant, ZombieBase zombie)
	{
		if (EntityHpText == null)
			return;

		int num = -10000;
		if (plant != null && plant == SelectedPlant)
		{
			num = (int)SelectedPlant.Hp;
		}
		else if (zombie != null && zombie == SelectedZombie)
		{
			num = SelectedZombie.Hp;
		}
		if (num > -10000)
		{
			if (num < 0)
			{
				num = 0;
			}
			EntityHpText.text = num.ToString();
		}
	}

	public void PlantDeadEvent(PlantBase plant)
	{
		if (plant == SelectedPlant)
		{
			if (EntityNameText != null) EntityNameText.text = "未选中植物";
			if (EntityHpText != null) EntityHpText.text = "???";
			SelectedPlant = null;
		}
	}

	public void ZombieDeadEvent(ZombieBase zombie)
	{
		if (zombie == SelectedZombie)
		{
			if (EntityNameText != null) EntityNameText.text = "未选中僵尸";
			if (EntityHpText != null) EntityHpText.text = "???";
			SelectedZombie = null;
		}
	}

	public void ChangeHpBtnEvent()
	{
		if (EntityHpInput != null && int.TryParse(EntityHpInput.text, out var result))
		{
			if (SelectedPlant != null)
			{
				SelectedPlant.CustomHp(result);
			}
			if (SelectedZombie != null)
			{
				SelectedZombie.CustomHp(result);
			}
		}
	}

	public void HypnoBtnEvent()
	{
		if (SelectedPlant != null)
		{
			SelectedPlant.Hypno();
		}
		if (SelectedZombie != null)
		{
			SelectedZombie.Hypno();
		}
	}

	public void DizzyBtnEvent()
	{
		if (SelectedPlant != null)
		{
			SelectedPlant.Dizzy(4);
		}
		if (SelectedZombie != null)
		{
			SelectedZombie.Dizzy(4);
		}
	}

	public void IceBtnEvent()
	{
		if (SelectedPlant != null)
		{
			SelectedPlant.Ice();
		}
		if (SelectedZombie != null)
		{
			SelectedZombie.Ice();
		}
	}

	public void ButterBtnEvent()
	{
		if (SelectedPlant != null)
		{
			SelectedPlant.Butter();
		}
		if (SelectedZombie != null)
		{
			SelectedZombie.Butter();
		}
	}

	public void SpeedSliderEvent()
	{
		if (SpeedSlider == null)
			return;

		int num = (int)SpeedSlider.value;
		float speed = 1f;
		switch (num)
		{
		case 0:
			speed = 0.2f;
			break;
		case 1:
			speed = 0.5f;
			break;
		case 3:
			speed = 1.5f;
			break;
		case 4:
			speed = 2f;
			break;
		case 5:
			speed = 5f;
			break;
		case 6:
			speed = 10f;
			break;
		}
		if (EntitySpeedText != null)
			EntitySpeedText.text = speed + "x";
		if (SelectedPlant != null)
		{
			SelectedPlant.CustomSpeed(speed);
		}
		if (SelectedZombie != null)
		{
			SelectedZombie.CustomSpeed(speed);
		}
	}

	public void AttackSliderEvent()
	{
		if (AttackSlider == null)
			return;

		int num = (int)AttackSlider.value;
		float value = 1f;
		switch (num)
		{
		case 0:
			value = 0f;
			break;
		case 1:
			value = 0.2f;
			break;
		case 2:
			value = 0.5f;
			break;
		case 4:
			value = 2f;
			break;
		case 5:
			value = 5f;
			break;
		case 6:
			value = 10f;
			break;
		case 7:
			value = 20f;
			break;
		case 8:
			value = 50f;
			break;
		}
		if (EntityAttackText != null)
			EntityAttackText.text = value + "x";
		if (SelectedPlant != null)
		{
			SelectedPlant.CustomAttack(value);
		}
		if (SelectedZombie != null)
		{
			SelectedZombie.CustomAttack(value);
		}
	}
}
