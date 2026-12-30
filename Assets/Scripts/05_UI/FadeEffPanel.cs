using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class FadeEffPanel : MonoBehaviour, IFadeEffectPresentation
{

	public float fadeDuration = 0.25f;

	private Image fadeImage;

	private Coroutine fadeCoroutine;

	private void Awake()
	{
		fadeImage = GetComponent<Image>();
	}

	private void OnDisable()
	{
		if (fadeCoroutine != null)
		{
			StopCoroutine(fadeCoroutine);
			fadeCoroutine = null;
		}
	}

	private void StartFade(IEnumerator routine)
	{
		if (!base.gameObject.activeSelf)
			base.gameObject.SetActive(true);

		if (fadeCoroutine != null)
			StopCoroutine(fadeCoroutine);

		fadeCoroutine = StartCoroutine(RunFade(routine));
	}

	private IEnumerator RunFade(IEnumerator routine)
	{
		yield return routine;
		fadeCoroutine = null;
		if (base.gameObject.activeSelf)
			base.gameObject.SetActive(false);
	}

	public void FadeOut()
	{
		StartFade(FadeRoutine(0f, 1f));
	}

	public void FadeIn()
	{
		StartFade(FadeRoutine(0.8f, 0f));
	}

	public void FadeOutIn(UnityAction action)
	{
		StartFade(FadeOutInRoutine(action));
	}

	private IEnumerator FadeRoutine(float startAlpha, float targetAlpha)
	{
		if (!(fadeImage == null))
		{
			float elapsedTime = 0f;
			Color color = fadeImage.color;
			color.a = startAlpha;
			fadeImage.color = color;
			yield return new WaitForSeconds(0.05f);
			while (elapsedTime < fadeDuration)
			{
				elapsedTime += Time.deltaTime;
				float t = Mathf.Clamp01(elapsedTime / fadeDuration);
				color.a = Mathf.Lerp(startAlpha, targetAlpha, t);
				fadeImage.color = color;
				yield return null;
			}
			color.a = targetAlpha;
			fadeImage.color = color;
		}
	}

	private IEnumerator FadeOutInRoutine(UnityAction action)
	{
		yield return FadeRoutine(0f, 1f);
		yield return new WaitForSeconds(0.1f);
		action?.Invoke();
		yield return FadeRoutine(1f, 0f);
	}
}
