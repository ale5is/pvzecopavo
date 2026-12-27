using System.Collections;
using FTRuntime;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

public abstract partial class ZombieBase
{
    protected void ResetAnimationSpeed()
	{
		if (IsOVer)
		{
			return;
		}
		if (State == ZombieState.Dead)
		{
			animator.speed = SpeedRate;
		}
		else if (IsStaticState())
		{
			animator.speed = 0f;
		}
		else if (State == ZombieState.Walk)
		{
			if (SpeedRate == 0f)
			{
				animator.speed = SpeedRate;
			}
			else
			{
				animator.speed = AnToSpeed / Mathf.Abs(Speed) * SpeedRate;
			}
		}
		else
		{
			animator.speed = SpeedRate;
		}
		AnimatorSpeedChange(animator.speed);
	}

    protected void ResetColor()
	{
		if (FrozenLevel > 0)
		{
			SetAllColor(new Color(1f - (float)FrozenLevel * 0.055f, 1f - (float)FrozenLevel * 0.05f, 1f - (float)FrozenLevel * 0.005f));
		}
		else if (needHypnoPurple)
		{
			SetAllColor(new Color(0.88f, 0.39f, 1f));
		}
		else
		{
			SetAllColor(new Color(1f, 1f, 1f));
		}
	}

    protected void SetAnimatorChange(int Change)
	{
		if (Change / 10 == 3 || State != ZombieState.Dead)
		{
			animator.SetInteger("Change", Change);
		}
	}

    protected void SetAllColor(Color color)
	{
		Color color2 = Color.white;
		if (WhiteWater != null)
		{
			color2 = new Color(WhiteWater.color.r, WhiteWater.color.g, WhiteWater.color.b, color.a);
		}
		for (int i = 0; i < sprites.Count; i++)
		{
			sprites[i].color = new Color(color.r, color.g, color.b, sprites[i].color.a);
		}
		if (WhiteWater != null)
		{
			WhiteWater.color = color2;
		}
	}

    protected void SetAlpha(float a)
	{
		for (int i = 0; i < sprites.Count; i++)
		{
			sprites[i].color = new Color(sprites[i].color.r, sprites[i].color.g, sprites[i].color.b, a);
		}
	}

    protected void SetAllBrightness(float color, SpriteRenderer noThis = null)
	{
		for (int i = 0; i < sprites.Count; i++)
		{
			if (sprites[i] != noThis)
			{
				sprites[i].material.SetFloat("_Brightness", color);
			}
		}
	}

    protected IEnumerator BrightnessEffect(float targetBright, UnityAction fun)
	{
		if (sprites.Count == 0 || sprites[0] == null || sprites[0].sharedMaterial == null)
		{
			fun?.Invoke();
			BrightCoroutine = null;
			yield break;
		}
		float currBright = sprites[0].material.GetFloat("_Brightness");
		while (currBright < targetBright)
		{
			yield return null;
			currBright += 5f * Time.deltaTime;
			SetAllBrightness(currBright, DoorRenderer);
		}
		while (1f < targetBright)
		{
			yield return null;
			targetBright -= 5f * Time.deltaTime;
			SetAllBrightness(targetBright, DoorRenderer);
		}
		SetAllBrightness(1f, DoorRenderer);
		fun?.Invoke();
		BrightCoroutine = null;
	}

    protected IEnumerator DoorBrightnessEffect(float targetBright, UnityAction fun)
	{
		float currBright = DoorRenderer.material.GetFloat("_Brightness");
		while (currBright < targetBright)
		{
			yield return null;
			currBright += 5f * Time.deltaTime;
			DoorRenderer.material.SetFloat("_Brightness", currBright);
		}
		while (1f < targetBright)
		{
			yield return null;
			targetBright -= 5f * Time.deltaTime;
			DoorRenderer.material.SetFloat("_Brightness", targetBright);
		}
		DoorRenderer.material.SetFloat("_Brightness", 1f);
		fun?.Invoke();
		DoorBrightCoroutine = null;
	}

    public virtual void AnimFailSound()
	{
		if (Random.Range(1, 3) == 1)
		{
			AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.Zombiefail1, base.transform.position);
		}
		else
		{
			AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.Zombiefail2, base.transform.position);
		}
	}

    public virtual SpriteRenderer GetEquipSprite(bool needClearEquip)
	{
		return null;
	}

    protected virtual void FrameChangeEvent(SwfClip swfClip)
	{
	}

    protected virtual void OnBurnEvent()
	{
	}

    protected virtual void OnAttackEvent()
	{
	}

    protected virtual void SpriteChangeEvent(Texture2D nextTexture)
	{
	}

    protected virtual void SpriteChangeEvent(Sprite nextSprite)
	{
	}

    protected virtual void CurrGridChangeEvent(Grid lastGrid)
	{
	}

    protected virtual void InWaterChangeEvent()
	{
	}

    public virtual void OutInWaterEvent()
	{
	}

    protected virtual void ChangeFacingEvent()
	{
	}

    public virtual void SpecialAnimEvent1()
	{
	}

    public virtual void SpecialAnimEvent2()
	{
	}

    public virtual void SpecialAnimEvent3()
	{
	}

    public virtual void SpecialAnimEvent4()
	{
	}

    public virtual void SpecialAnimEvent5()
	{
	}

    public virtual void SpecialAnimEvent6()
	{
	}
}
