using System.Collections.Generic;
using UnityEngine;

namespace StartScene
{
	public class AlmanacScence : MonoBehaviour
	{
		public static AlmanacScence Instance;

		public Transform MenuPage;

		public Transform CardPage;

		public Transform BackMenuBtn;

		public SpriteRenderer TitleBarREderer;

		public TextMesh TitleBarText1;

		public TextMesh TitleBarText2;

		public Sprite Bar2;

		public Sprite Bar3;

		public Sprite Bar4;

		public Transform PlantPage;

		public Transform ZombiePage;

		public Transform MapPage;

		public Transform WeatherPage;

		public Transform CmdPage;

		public Transform OtherPage;

		private int PageNum;

		private bool isZombiePage;

		private List<AlmanacCardSlot> cardSlots = new List<AlmanacCardSlot>();

		private void Awake()
		{
			Instance = this;
		}

		private void OnDestroy()
		{
			if (Instance == this)
				Instance = null;
		}

		public void InitAlmanac()
		{
			if (CardPage == null || GameManager.Instance == null ||
				GameManager.Instance.GameConf == null ||
				GameManager.Instance.GameConf.AlmanacCardSlot == null)
			{
				Debug.LogError("[AlmanacScence] Almanac card page or slot prefab is missing.");
				return;
			}

			bool rebuildSlots = cardSlots.Count != 48 || cardSlots.Contains(null);
			if (rebuildSlots)
			{
				for (int i = 0; i < cardSlots.Count; i++)
				{
					if (cardSlots[i] != null)
						Object.Destroy(cardSlots[i].gameObject);
				}
				cardSlots.Clear();
				CardPage.transform.localScale = Vector3.one;
				for (int i = 0; i < 6; i++)
				{
					for (int j = 0; j < 8; j++)
					{
						GameObject slotObject = Object.Instantiate(
							GameManager.Instance.GameConf.AlmanacCardSlot
						);
						AlmanacCardSlot component = slotObject != null
							? slotObject.GetComponent<AlmanacCardSlot>()
							: null;
						if (component == null)
						{
							if (slotObject != null)
								Object.Destroy(slotObject);
							Debug.LogError("[AlmanacScence] Almanac slot prefab is missing AlmanacCardSlot.");
							continue;
						}

						component.transform.SetParent(CardPage, false);
						component.transform.localPosition = new Vector3(1.2f * j, -1.6f * i);
						cardSlots.Add(component);
					}
				}
			}

			BackMenu();
		}

		public void BackMenu()
		{
			isZombiePage = false;
			if (TitleBarREderer != null) TitleBarREderer.sprite = Bar2;
			if (TitleBarText1 != null)
			{
				TitleBarText1.color = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);
				TitleBarText1.text = "大 图 鉴  -  目 录";
			}
			if (TitleBarText2 != null) TitleBarText2.text = "大 图 鉴  -  目 录";
			if (MenuPage != null) MenuPage.localScale = Vector3.one;
			if (BackMenuBtn != null) BackMenuBtn.localScale = Vector3.zero;
			if (PlantPage != null) PlantPage.localScale = Vector3.zero;
			if (ZombiePage != null) ZombiePage.localScale = Vector3.zero;
			if (MapPage != null) MapPage.localScale = Vector3.zero;
			if (WeatherPage != null) WeatherPage.localScale = Vector3.zero;
			if (CmdPage != null) CmdPage.localScale = Vector3.zero;
			if (OtherPage != null) OtherPage.localScale = Vector3.zero;
			if (CardPage != null) CardPage.localScale = Vector3.zero;
			if (AlmcPlantLoader.Instance != null)
				AlmcPlantLoader.Instance.ClearPlantAndZombie();
		}

		public void OpenPlantPage()
		{
			IChooserPresentation chooserPresentation = UIManager.Instance != null
				? UIManager.Instance.ChooserPresentation
				: null;
			if (chooserPresentation == null ||
				CardPage == null || cardSlots.Count == 0)
				return;

			UIPlantCardNC[] cardInfos = chooserPresentation.GetPlantCardInfos(0);
			if (cardInfos == null || cardInfos.Length == 0)
				return;

			PageNum = 0;
			for (int i = 0; i < cardSlots.Count; i++)
			{
				if (cardSlots[i] == null)
					continue;
				if (i < cardInfos.Length)
					cardSlots[i].UpdateInfo(cardInfos[i]);
				else
					cardSlots[i].ResetInfo();
			}

			if (TitleBarREderer != null) TitleBarREderer.sprite = Bar3;
			if (TitleBarText1 != null)
			{
				TitleBarText1.color = new Color32(210, 156, 42, byte.MaxValue);
				TitleBarText1.text = "大 图 鉴  -  植 物";
			}
			if (TitleBarText2 != null) TitleBarText2.text = "大 图 鉴  -  植 物";
			if (MenuPage != null) MenuPage.localScale = Vector3.zero;
			if (PlantPage != null) PlantPage.localScale = Vector3.one;
			CardPage.localScale = Vector3.one;
			if (BackMenuBtn != null) BackMenuBtn.localScale = new Vector3(1f, 1.5f, 1f);
			if (cardSlots[0] != null) cardSlots[0].LoadThis();
		}

		public void NextPage()
		{
			IChooserPresentation chooserPresentation = UIManager.Instance != null
				? UIManager.Instance.ChooserPresentation
				: null;
			if (chooserPresentation == null)
				return;

			int pageCount = isZombiePage
				? chooserPresentation.GetZombiePageCount()
				: chooserPresentation.GetPlantPageCount();

			if (pageCount == 0)
				return;

			PageNum = (PageNum + 1) % pageCount;
			UIPlantCardNC[] cardInfos = isZombiePage
				? chooserPresentation.GetZombieCardInfos(PageNum)
				: chooserPresentation.GetPlantCardInfos(PageNum);
			if (cardInfos == null)
				return;

			for (int i = 0; i < cardSlots.Count; i++)
			{
				if (cardSlots[i] == null)
					continue;
				if (i < cardInfos.Length)
					cardSlots[i].UpdateInfo(cardInfos[i]);
				else
					cardSlots[i].ResetInfo();
			}
		}

		public void OpenZombiePage()
		{
			IChooserPresentation chooserPresentation = UIManager.Instance != null
				? UIManager.Instance.ChooserPresentation
				: null;
			if (chooserPresentation == null ||
				CardPage == null || cardSlots.Count == 0)
				return;

			UIPlantCardNC[] cardInfos = chooserPresentation.GetZombieCardInfos(0);
			if (cardInfos == null || cardInfos.Length == 0)
				return;

			PageNum = 0;
			for (int i = 0; i < cardSlots.Count; i++)
			{
				if (cardSlots[i] == null)
					continue;
				if (i < cardInfos.Length)
					cardSlots[i].UpdateInfo(cardInfos[i]);
				else
					cardSlots[i].ResetInfo();
			}

			if (TitleBarREderer != null) TitleBarREderer.sprite = Bar4;
			if (TitleBarText1 != null)
			{
				TitleBarText1.color = new Color32(0, 196, 0, byte.MaxValue);
				TitleBarText1.text = "大 图 鉴  -  僵 尸";
			}
			if (TitleBarText2 != null) TitleBarText2.text = "大 图 鉴  -  僵 尸";
			if (MenuPage != null) MenuPage.localScale = Vector3.zero;
			if (ZombiePage != null) ZombiePage.localScale = Vector3.one;
			CardPage.localScale = Vector3.one;
			if (BackMenuBtn != null) BackMenuBtn.localScale = new Vector3(1f, 1.5f, 1f);
			if (cardSlots[0] != null) cardSlots[0].LoadThis();
		}

		public void OpenMapPage()
		{
			if (TitleBarREderer != null) TitleBarREderer.sprite = Bar3;
			if (TitleBarText1 != null)
			{
				TitleBarText1.color = new Color32(210, 156, 42, byte.MaxValue);
				TitleBarText1.text = "大 图 鉴  -  地 图";
			}
			if (TitleBarText2 != null) TitleBarText2.text = "大 图 鉴  -  地 图";
			if (MenuPage != null) MenuPage.localScale = Vector3.zero;
			if (MapPage != null) MapPage.localScale = Vector3.one;
			if (BackMenuBtn != null) BackMenuBtn.localScale = new Vector3(1f, 1.5f, 1f);
		}

		public void OpenWeatherPage()
		{
			if (TitleBarREderer != null) TitleBarREderer.sprite = Bar3;
			if (TitleBarText1 != null)
			{
				TitleBarText1.color = new Color32(210, 156, 42, byte.MaxValue);
				TitleBarText1.text = "大 图 鉴  -  天 气";
			}
			if (TitleBarText2 != null) TitleBarText2.text = "大 图 鉴  -  天 气";
			if (MenuPage != null) MenuPage.localScale = Vector3.zero;
			if (WeatherPage != null) WeatherPage.localScale = Vector3.one;
			if (BackMenuBtn != null) BackMenuBtn.localScale = new Vector3(1f, 1.5f, 1f);
		}

		public void OpenCmdPage()
		{
			if (TitleBarREderer != null) TitleBarREderer.sprite = Bar3;
			if (TitleBarText1 != null)
			{
				TitleBarText1.color = new Color32(210, 156, 42, byte.MaxValue);
				TitleBarText1.text = "大 图 鉴  -  指 令";
			}
			if (TitleBarText2 != null) TitleBarText2.text = "大 图 鉴  -  指 令";
			if (MenuPage != null) MenuPage.localScale = Vector3.zero;
			if (CmdPage != null) CmdPage.localScale = Vector3.one;
			if (BackMenuBtn != null) BackMenuBtn.localScale = new Vector3(1f, 1.5f, 1f);
		}

		public void OpenOtherPage()
		{
			if (TitleBarREderer != null) TitleBarREderer.sprite = Bar3;
			if (TitleBarText1 != null)
			{
				TitleBarText1.color = new Color32(210, 156, 42, byte.MaxValue);
				TitleBarText1.text = "大 图 鉴  -  其 他";
			}
			if (TitleBarText2 != null) TitleBarText2.text = "大 图 鉴  -  其 他";
			if (MenuPage != null) MenuPage.localScale = Vector3.zero;
			if (OtherPage != null) OtherPage.localScale = Vector3.one;
			if (BackMenuBtn != null) BackMenuBtn.localScale = new Vector3(1f, 1.5f, 1f);
		}
	}
}
