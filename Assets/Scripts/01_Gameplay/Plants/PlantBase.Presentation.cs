using System.Collections;
using FTRuntime;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

public abstract partial class PlantBase
{
    protected IEnumerator BrightnessEffect(float targetBright, UnityAction fun)
	{
		if (renderers == null || renderers.Count == 0 || renderers[0] == null || renderers[0].sharedMaterial == null)
		{
			fun?.Invoke();
			BrightCoroutine = null;
			yield break;
		}
		float currBright = renderers[0].material.GetFloat("_Brightness");
		while (currBright < targetBright)
		{
			yield return null;
			currBright += 5f * Time.deltaTime;
			SetAllBrightness(currBright);
		}
		while (1f < targetBright)
		{
			yield return null;
			targetBright -= 5f * Time.deltaTime;
			SetAllBrightness(targetBright);
		}
		SetAllBrightness(1f);
		fun?.Invoke();
		BrightCoroutine = null;
	}

    protected IEnumerator BrightnessEffect2(float wantBright, UnityAction fun)
	{
		float currBright = 1f;
		while (currBright < wantBright)
		{
			yield return null;
			if (Time.deltaTime > 0f)
			{
				currBright += Time.deltaTime;
				SetAllBrightness(currBright);
			}
		}
		SetAllBrightness(1f);
		fun?.Invoke();
	}

    private IEnumerator CloseEyes()
	{
		while (true)
		{
			yield return new WaitForSeconds(2f);
			if (!isSleeping && Random.Range(0, 6) > 4 && !IsStaticState())
			{
				if (haveSpEye)
				{
					SetEyeTex(100);
				}
				isClosingEye = true;
				yield return new WaitForSeconds(0.1f);
				SetEyeTex(1);
				if (EyeREnderer != null)
				{
					EyeREnderer.material.SetTexture("_EyeTex", (eye1 == null) ? null : eye1.texture);
				}
				yield return new WaitForSeconds(0.1f);
				SetEyeTex(2);
				if (EyeREnderer != null)
				{
					EyeREnderer.material.SetTexture("_EyeTex", (eye2 == null) ? null : eye2.texture);
				}
				yield return new WaitForSeconds(0.1f);
				SetEyeTex(1);
				if (EyeREnderer != null)
				{
					EyeREnderer.material.SetTexture("_EyeTex", (eye1 == null) ? null : eye1.texture);
				}
				yield return new WaitForSeconds(0.1f);
				SetEyeTex(0);
				if (EyeREnderer != null)
				{
					EyeREnderer.material.SetTexture("_EyeTex", null);
				}
				isClosingEye = false;
			}
		}
	}

    private GameObject GetPooledPlantEffect(GameObject prefab, string effectName)
	{
		if (prefab == null)
		{
			Debug.LogWarning("[PlantBase] Cannot spawn " + effectName + ": prefab is not configured.");
			return null;
		}
		if (PoolManager.Instance == null)
		{
			Debug.LogWarning("[PlantBase] Cannot spawn " + effectName + ": PoolManager is unavailable.");
			return null;
		}
		GameObject effect = PoolManager.Instance.GetRuntimeObj(prefab);
		if (effect == null)
			Debug.LogWarning("[PlantBase] Pool could not provide " + effectName + ".");
		return effect;
	}

    public virtual void OpenBlackAndWhite(bool isOpen)
	{
		if (isOpen)
		{
			for (int i = 0; i < renderers.Count; i++)
			{
				renderers[i].material.SetInt("_OpenGray", 1);
			}
		}
		else
		{
			for (int j = 0; j < renderers.Count; j++)
			{
				renderers[j].material.SetInt("_OpenGray", 0);
			}
		}
	}

    protected virtual void PlayAnim(string name, int layer)
	{
		animator.Play(name, layer, 0f);
	}

    protected void ResetAnimationSpeed(bool s = false)
	{
		if (Hp <= 0f)
		{
			return;
		}
		float speed = 0f;
		if (IsStaticState() || BaseAnimSpeed == 0f)
		{
			CDTimeScale = 0f;
		}
		else
		{
			CDTimeScale = SpeedRate;
			speed = SpeedRate * BaseAnimSpeed;
		}
		animator.speed = speed;
		if ((PaperSwfClips.Count > 0) & s)
		{
			AnimatorClipInfo[] currentAnimatorClipInfo = animator.GetCurrentAnimatorClipInfo(0);
			if (currentAnimatorClipInfo.Length != 0)
			{
				string item = currentAnimatorClipInfo[0].clip.name;
				if (animator.IsInTransition(0))
				{
					AnimatorClipInfo[] nextAnimatorClipInfo = animator.GetNextAnimatorClipInfo(0);
					if (nextAnimatorClipInfo.Length > 0 && nextAnimatorClipInfo[0].clip != null)
					{
						item = nextAnimatorClipInfo[0].clip.name;
					}
				}
				if (!isStopAnim)
				{
					if (DontPlayAnim.Contains(item))
					{
						animator.speed = 0f;
						isStopAnim = true;
					}
					else
					{
						animator.speed = speed;
					}
				}
				else
				{
					isStopAnim = false;
					animator.speed = speed;
				}
			}
		}
		SetAnimSpeed(animator.speed);
	}

    protected void ResetColor()
	{
		float a = renderers[0].color.a;
		if (FrozenLevel > 0)
		{
			SetColor(new Color(1f - (float)FrozenLevel * 0.055f, 1f - (float)FrozenLevel * 0.05f, 1f - (float)FrozenLevel * 0.005f, a));
		}
		else if (needHypnoPurple)
		{
			SetColor(new Color(0.88f, 0.39f, 1f, a));
		}
		else if (LV.Instance != null && LV.Instance.CurrLVType == LVType.IZombie)
		{
			SetColor(new Color(1f, 0.745f, 0.51f, a));
		}
		else
		{
			SetColor(new Color(1f, 1f, 1f, a));
		}
	}

    private void SetAllBrightness(float value)
	{
		if (renderers != null)
		{
			for (int i = 0; i < renderers.Count; i++)
			{
				if (renderers[i] != null && renderers[i].sharedMaterial != null)
				{
					renderers[i].material.SetFloat("_Brightness", value);
				}
			}
		}
		OwnerSetBrightness(value);
	}

    private void SetAlpha(float a)
	{
		Color color = renderers[0].color;
		SetColor(new Color(color.r, color.g, color.b, a));
	}

    protected void SetAnimChange(int Integ)
	{
		animator.SetInteger("Change", Integ);
		for (int i = 0; i < PaperSwfClips.Count; i++)
		{
			PaperSwfClips[i].SetInteger("Change", Integ);
		}
		WaitAnim();
	}

    private void SetAnimSpeed(float speed)
	{
		animator.speed = speed;
		for (int i = 0; i < PaperSwfClips.Count; i++)
		{
			PaperSwfClips[i].speed = speed;
		}
		ResetAnimSpeedEvent(speed);
	}

    private void SetColor(Color color)
	{
		for (int i = 0; i < renderers.Count; i++)
		{
			renderers[i].color = color;
		}
		OwnerSetColor(color);
	}

    protected virtual void SetEyeTex(int EyeType)
	{
	}

    private void SetPaper()
	{
		if (PaperSwfClips.Count > 0)
		{
			return;
		}
		Animator component = Object.Instantiate(animator.transform.gameObject).GetComponent<Animator>();
		component.transform.position = animator.transform.position + new Vector3(-0.03f, 0.03f);
		PaperSwfClips.Add(component);
		Animator component2 = Object.Instantiate(animator.transform.gameObject).GetComponent<Animator>();
		component2.transform.position = animator.transform.position + new Vector3(0.02f, -0.02f);
		PaperSwfClips.Add(component2);
		Animator component3 = Object.Instantiate(animator.transform.gameObject).GetComponent<Animator>();
		component3.transform.position = animator.transform.position + new Vector3(0.04f, -0.04f);
		PaperSwfClips.Add(component3);
		for (int i = 0; i < PaperSwfClips.Count; i++)
		{
			Color32 color = new Color32(184, 152, 126, byte.MaxValue);
			PaperSwfClips[i].transform.SetParent(animator.transform);
			PaperSwfClips[i].GetComponent<SortingGroup>().sortingOrder = -1;
			PaperSwfClips[i].GetComponent<PlantAnimEvent>().EventDisable = true;
			if (i == 2)
			{
				color = new Color32(124, 88, 60, byte.MaxValue);
				PaperSwfClips[i].GetComponent<SortingGroup>().sortingOrder = -2;
			}
			SpriteRenderer[] componentsInChildren = PaperSwfClips[i].transform.GetComponentsInChildren<SpriteRenderer>();
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				componentsInChildren[j].GetComponent<Renderer>().material.SetInt("_OpenSolid", 1);
				componentsInChildren[j].GetComponent<Renderer>().material.SetColor("_SolideColor", color);
			}
		}
		ResetAnimationSpeed();
	}

    protected void SetSprite(string name, Sprite sprite)
	{
		for (int i = 0; i < PaperSwfClips.Count; i++)
		{
			PaperSwfClips[i].transform.Find(name).GetComponent<SpriteRenderer>().sprite = sprite;
		}
	}

    protected void SetSpriteEnable(string name, bool enable)
	{
		for (int i = 0; i < PaperSwfClips.Count; i++)
		{
			PaperSwfClips[i].transform.Find(name).GetComponent<SpriteRenderer>().enabled = enable;
		}
	}

    public void StartFlash()
	{
		if (!(CarryPlant != null))
		{
			isFlash = true;
			FlashCoroutine = StartCoroutine(flash());
		}
	}

    public void StopFlash()
	{
		if (FlashCoroutine != null)
		{
			StopCoroutine(FlashCoroutine);
		}
		isFlash = false;
		for (int i = 0; i < renderers.Count; i++)
		{
			renderers[i].material.SetColor("_Color", Color.white);
		}
	}

    public void WaitAnim()
	{
		if (LV.Instance != null && LV.Instance.CurrLVType == LVType.IZombie)
		{
			if (WaitAnimChange != null)
			{
				StopCoroutine(WaitAnimChange);
			}
			WaitAnimChange = StartCoroutine(sss());
		}
	}

    private IEnumerator flash()
	{
		float a = 1f;
		while (isFlash)
		{
			if (a >= 0.5f)
			{
				while (a > 0.5f)
				{
					yield return null;
					if (isFlash)
					{
						a -= Time.deltaTime * 1f;
						for (int i = 0; i < renderers.Count; i++)
						{
							renderers[i].material.SetColor("_Color", new Color(a, a, a));
						}
					}
				}
			}
			else
			{
				if (!(a <= 0.5f))
				{
					continue;
				}
				while (a < 0.95f)
				{
					yield return null;
					if (isFlash)
					{
						a += Time.deltaTime * 1f;
						for (int j = 0; j < renderers.Count; j++)
						{
							renderers[j].material.SetColor("_Color", new Color(a, a, a));
						}
					}
				}
			}
		}
	}

    private IEnumerator sss()
	{
		if (animator == null)
		{
			yield break;
		}

		AnimatorClipInfo[] currentAnimatorClipInfo = animator.GetCurrentAnimatorClipInfo(0);
		if (currentAnimatorClipInfo.Length == 0 || currentAnimatorClipInfo[0].clip == null)
		{
			yield break;
		}

		string lastAnim = currentAnimatorClipInfo[0].clip.name;
		while (true)
		{
			if (Time.timeScale > 0f)
			{
				currentAnimatorClipInfo = animator.GetCurrentAnimatorClipInfo(0);
				if (animator.IsInTransition(0) ||
					(currentAnimatorClipInfo.Length > 0 && currentAnimatorClipInfo[0].clip != null && currentAnimatorClipInfo[0].clip.name != lastAnim))
				{
					break;
				}
			}
			yield return null;
		}
		ResetAnimationSpeed(s: true);
	}
}
