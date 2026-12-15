using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class EffectPanel : MonoBehaviour
{
	public static EffectPanel Instance;

	private Image panel;

	private bool Displaying;

	private void Awake()
	{
		Instance = this;
	}

	private void Start()
	{
		panel = base.transform.GetComponent<Image>();
		if (panel != null)
		{
			panel.gameObject.SetActive(value: false);
			panel.color = new Color(1f, 1f, 1f, 0f);
		}
		Displaying = false;
	}

	public void LvReset()
	{
		StopAllCoroutines();
		Displaying = false;
		if (panel != null)
		{
			panel.color = new Color(1f, 1f, 1f, 0f);
			panel.gameObject.SetActive(value: false);
		}
	}

	public void WinGame(Booty moneyBag)
	{
		if (Displaying || panel == null)
			return;

		StopAllCoroutines();
		Displaying = true;
		panel.gameObject.SetActive(value: true);
		StartCoroutine(PanelColorEF(moneyBag));
	}

	private IEnumerator PanelColorEF(Booty moneyBag)
	{
		if (AudioManager.Instance != null &&
			GameManager.Instance != null &&
			GameManager.Instance.AudioConf != null)
		{
			AudioManager.Instance.PlayEFAudio(
				GameManager.Instance.AudioConf.LightFill,
				base.transform.position,
				isAll: true
			);
		}
		float a = 0f;
		while (a < 1f)
		{
			panel.color = new Color(1f, 1f, 1f, a);
			a += 2f * Time.deltaTime;
			yield return null;
		}
		yield return new WaitForSeconds(0.2f);
		if (LVManager.Instance != null)
			LVManager.Instance.GameWin(moneyBag);
		while (a > 0f)
		{
			panel.color = new Color(1f, 1f, 1f, a);
			a -= 4f * Time.deltaTime;
			yield return null;
		}
		panel.gameObject.SetActive(value: false);
		Displaying = false;
	}

	public void Spark(Color color, float time, Vector2 pos)
	{
		if (Displaying ||
			panel == null ||
			MapManager.Instance == null ||
			CameraControl.Instance == null ||
			MapManager.Instance.GetCurrMap(pos) != CameraControl.Instance.CurrMap)
		{
			return;
		}

		// A newer spark replaces the previous timer so an older timeout
		// cannot hide a more recent effect.
		StopAllCoroutines();
		panel.gameObject.SetActive(value: true);
		panel.color = color;
		StartCoroutine(WaitTime(time));
	}

	private IEnumerator WaitTime(float time)
	{
		yield return new WaitForSeconds(time);
		if (panel != null)
		{
			panel.color = new Color(1f, 1f, 1f, 0f);
			panel.gameObject.SetActive(value: false);
		}
	}
}
