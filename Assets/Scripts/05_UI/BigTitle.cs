using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class BigTitle : MonoBehaviour
{
	public static BigTitle Instance;

	private IBigTitleView view;
	private Text TitleText => view != null ? view.TitleText : null;
	private Text BlackText => view != null ? view.BlackText : null;

	private bool isSpark;

	private bool isUp;

	private float Intensity;

	private void Awake()
	{
		Instance = this;
		IBigTitleView[] views = GetComponents<MonoBehaviour>()
			.OfType<IBigTitleView>().ToArray();
		if (views.Length != 1)
		{
			Debug.LogError("[BigTitle] Expected exactly one same-object BigTitle view provider.", this);
		}
		else
		{
			view = views[0];
		}
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	private void Start()
	{
		base.gameObject.SetActive(value: false);
	}

	private void Update()
	{
		if (Intensity < 0.8f)
		{
			Intensity = 0.8f;
		}
		Color color = new Color(0.81f, 0.87f, 0.62f);
		if (!isSpark)
		{
			return;
		}
		if (isUp)
		{
			Intensity += Time.deltaTime * 0.8f;
			if (Intensity > 1.1f)
			{
				isUp = false;
			}
		}
		else
		{
			Intensity -= Time.deltaTime * 0.8f;
			if (Intensity < 0.8f)
			{
				isUp = true;
			}
		}
		color *= Intensity;
		if (TitleText != null)
			TitleText.color = new Color(color.r, color.g, color.b, 1f);
	}

	public void LvReset()
	{
		StopAllCoroutines();
		isSpark = false;
		base.gameObject.SetActive(value: false);
	}

	public void DisPlayInfo(string msg, int time, UnityAction action)
	{
		StopAllCoroutines();
		isSpark = true;
		Intensity = 1f;
		if (TitleText != null)
			TitleText.text = msg;
		if (BlackText != null)
			BlackText.text = msg;
		base.gameObject.SetActive(value: true);
		StartCoroutine(DoFuncWait(action, time));
	}

	protected IEnumerator DoFuncWait(UnityAction fun, float time)
	{
		yield return new WaitForSeconds(time);
		fun?.Invoke();
		base.gameObject.SetActive(value: false);
	}
}
