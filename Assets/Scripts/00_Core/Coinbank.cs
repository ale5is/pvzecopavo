using UnityEngine;
using UnityEngine.UI;

public class Coinbank : MonoBehaviour
{
	public static Coinbank Instance;

	private Text CoinbankText;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(base.gameObject);
			return;
		}

		Instance = this;
		Transform textTransform = base.transform.Find("Cointext");
		CoinbankText = textTransform != null
			? textTransform.GetComponent<Text>()
			: null;

		if (CoinbankText == null)
		{
			Debug.LogError("[Coinbank] Cointext child with a Text component is missing.");
		}

		base.gameObject.SetActive(value: false);
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	public Vector3 GetCoinbankTextPos()
	{
		if (CoinbankText != null)
			return CoinbankText.transform.position;

		Camera mainCamera = Camera.main;
		return mainCamera != null
			? mainCamera.WorldToScreenPoint(base.transform.position)
			: Vector3.zero;
	}

	public void UpdateCoinbankNum(int Num)
	{
		if (CoinbankText != null)
			CoinbankText.text = Num.ToString();
	}

	public void ShowCoinbank()
	{
		CancelInvoke();
		base.gameObject.SetActive(value: true);
		Invoke("HideCoinbank", 5f);
	}

	private void HideCoinbank()
	{
		base.gameObject.SetActive(value: false);
	}
}
