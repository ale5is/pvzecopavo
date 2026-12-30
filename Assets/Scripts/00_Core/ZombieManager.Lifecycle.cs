using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public partial class ZombieManager
{
public void ResetAllSpeedRate()
{
	for (int i = 0; i < zombies.Count; i++)
	{
		if (zombies[i] != null) zombies[i].ResetSpeedRate();
	}
	for (int j = 0; j < hypnoZombies.Count; j++)
	{
		if (hypnoZombies[j] != null) hypnoZombies[j].ResetSpeedRate();
	}
}

public void GameOverPause()
{
	for (int i = 0; i < zombies.Count; i++)
	{
		if (zombies[i] != null) zombies[i].GameOverFakeDeath();
	}
	for (int j = 0; j < hypnoZombies.Count; j++)
	{
		if (hypnoZombies[j] != null) hypnoZombies[j].GameOverFakeDeath();
	}
}

public void ClearAllZombie()
{
	AllZombieDeadAction = null;
	while (zombies.Count > 0)
	{
		ZombieBase zombie = zombies[0];
		if (zombie != null)
			zombie.DirectDead(canDropItem: false, 0f, synClient: true);
		else
			zombies.RemoveAt(0);
	}
	while (hypnoZombies.Count > 0)
	{
		ZombieBase zombie = hypnoZombies[0];
		if (zombie != null)
			zombie.DirectDead(canDropItem: false, 0f, synClient: true);
		else
			hypnoZombies.RemoveAt(0);
	}
	zombies.Clear();
	hypnoZombies.Clear();
}

public void LvReset()
{
	AllZombieDeadAction = null;
	for (int i = 0; i < zombies.Count; i++)
	{
		if (zombies[i] != null)
		{
			UnityEngine.Object.Destroy(zombies[i].gameObject);
		}
	}
	for (int j = 0; j < hypnoZombies.Count; j++)
	{
		if (hypnoZombies[j] != null)
		{
			UnityEngine.Object.Destroy(hypnoZombies[j].gameObject);
		}
	}
	zombies.Clear();
	hypnoZombies.Clear();
}

public int BigHurtAllZombie()
{
	List<ZombieBase> list = new List<ZombieBase>(zombies);
	int count = 0;
	for (int i = 0; i < list.Count; i++)
	{
		if (list[i] == null) continue;
		count++;
		list[i].Hurt(1000000, Vector2.zero, isHard: false, HitSound: false);
	}
	return count;
}

public int BigHurtMapZombie(MapBase map)
{
	List<ZombieBase> list = new List<ZombieBase>(zombies);
	int num = 0;
	for (int i = 0; i < list.Count; i++)
	{
		if (list[i] != null && MapManager.Instance != null &&
		    list[i].GetCurrentMap() == map)
		{
			num++;
			list[i].Hurt(1000000, Vector2.zero, isHard: false, HitSound: false);
		}
	}
	return num;
}

public void ZombieStartIdel()
{
	if (zombies.Count != 0)
	{
		for (int i = 0; i < zombies.Count; i++)
		{
			if (zombies[i] != null) zombies[i].StartIdel();
		}
	}
}

private void CheckAllZombieDeadForLV(ZombieBase zombie)
{
	if (GameManager.Instance == null || GameManager.Instance.isClient ||
	    LVManager.Instance == null || !LVManager.Instance.InGame || LV.Instance == null)
		return;
	if (LV.Instance.CurrLVType == LVType.IZombie && zombies.Count == 0 &&
	    LvItemManager.Instance != null && LvItemManager.Instance.GetIZbrainNum() > 0 &&
	    PlayerManager.Instance != null &&
	    PlayerManager.Instance.SeedBankCardInventoryContext != null &&
	    PlayerManager.Instance.SeedBankCardInventoryContext.AllNoSunPlace())
	{
		LVManager.Instance.GameOver2();
	}
	LVManager.Instance.OnZombieDeadEvent();
	if (zombies.Count == 0)
	{
		if (AllZombieDeadAction != null)
		{
			AllZombieDeadAction();
		}
		if (LVManager.Instance.LvSpawnisOver)
		{
			LVManager.Instance.SettleLv(zombie.transform.position);
		}
		if (LV.Instance.CurrLVType == LVType.VaseBreaker &&
		    LvItemManager.Instance != null && LvItemManager.Instance.GetVaseNum() == 0)
		{
			LVManager.Instance.SettleLv(zombie.transform.position);
		}
	}
	if (MapManager.Instance != null && MapManager.Instance.mapList != null)
	{
		for (int i = 0; i < MapManager.Instance.mapList.Count; i++)
		{
			if (MapManager.Instance.mapList[i] != null)
				MapManager.Instance.mapList[i].ZombieDeadEvent(zombie);
		}
	}
}

public void AddAllZombieDeadAction(UnityAction action)
{
	AllZombieDeadAction = (UnityAction)Delegate.Combine(AllZombieDeadAction, action);
}

public void RemoveAllZombieDeadAction(UnityAction action)
{
	AllZombieDeadAction = (UnityAction)Delegate.Remove(AllZombieDeadAction, action);
}

private void Yell()
{
}

private IEnumerator DoYell()
{
	while (true)
	{
		if (zombies.Count > 0 && UnityEngine.Random.Range(0, 10) > 8)
		{
			AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.ZombieYell, base.transform.position, isAll: true);
		}
		yield return new WaitForSeconds(5f);
	}
}
}
