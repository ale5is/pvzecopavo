using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StartScene
{
	public class StoreScence : MonoBehaviour
	{
		public static StoreScence Instance;
		public bool IsOpen { get; private set; }

		public Sprite SoldOut;

		public Sprite ComingSoon;

		public Animator CarAnimator;

		public Transform DaveBubble;

		public TextMesh DaveText;

		public TextMesh MoneyText;

		public BoxCollider2D NextBtn;

		public BoxCollider2D PrevBtn;

		public CrazyDave crazyDave;

		public List<Transform> ItemPages = new List<Transform>();

		private int currPage;

		private Coroutine CloseBubbleCoroutine;

		public int CurrPage
		{
			get
			{
				return currPage;
			}
			set
			{
				if (ItemPages == null || ItemPages.Count == 0)
				{
					currPage = 0;
					return;
				}

				int previousIndex = currPage;
				if (value >= ItemPages.Count)
					currPage = 0;
				else if (value < 0)
					currPage = ItemPages.Count - 1;
				else
					currPage = value;

				if (previousIndex >= 0 &&
					previousIndex < ItemPages.Count &&
					ItemPages[previousIndex] != null)
				{
					ItemPages[previousIndex].localScale = Vector3.zero;
				}

				if (ItemPages[currPage] != null)
					ItemPages[currPage].localScale = Vector3.one;
			}
		}

		private void Awake()
		{
			Instance = this;
		}

		private void OnDestroy()
		{
			if (Instance == this)
				Instance = null;
			IsOpen = false;
		}

		private void Start()
		{
			if (crazyDave != null)
				crazyDave.gameObject.SetActive(false);
			if (PrevBtn != null) PrevBtn.enabled = true;
			if (NextBtn != null) NextBtn.enabled = true;
		}

		public void OpenAndInitStore()
		{
			if (ItemPages == null || ItemPages.Count == 0 ||
				GameManager.Instance == null ||
				GameManager.Instance.LocalPlayerSave == null)
			{
				Debug.LogError("[StoreScence] Cannot open the store without pages and an active player profile.");
				return;
			}
			IsOpen = true;

			for (int i = 0; i < ItemPages.Count; i++)
			{
				if (ItemPages[i] != null)
					ItemPages[i].localScale = Vector3.zero;
			}
			bool canChangePage = GameManager.Instance.LocalPlayerSave.StoreLvl > 1;
			if (NextBtn != null)
				NextBtn.transform.localScale = canChangePage ? new Vector3(1.05f, 1.05f, 1f) : Vector3.zero;
			if (PrevBtn != null)
				PrevBtn.transform.localScale = canChangePage ? new Vector3(1.05f, 1.05f, 1f) : Vector3.zero;

			CurrPage = 0;
			StopAllCoroutines();
			if (PrevBtn != null) PrevBtn.enabled = true;
			if (NextBtn != null) NextBtn.enabled = true;
			if (CarAnimator != null)
				CarAnimator.Play("CarStart", 0, 0f);
			if (crazyDave != null)
			{
				crazyDave.gameObject.SetActive(true);
				crazyDave.StoreOpneInit();
			}
			for (int j = 0; j < ItemPages.Count; j++)
			{
				if (ItemPages[j] == null)
					continue;
				StoreGoods[] componentsInChildren = ItemPages[j].GetComponentsInChildren<StoreGoods>();
				for (int k = 0; k < componentsInChildren.Length; k++)
				{
					componentsInChildren[k].InitGoods();
				}
			}
			if (crazyDave != null && DaveText != null)
				StartCoroutine(DaveSmallTalk());
			if (CameraControl.Instance != null)
				CameraControl.Instance.SetPosition(new Vector2(transform.position.x, transform.position.y));
			if (DaveBubble != null)
				DaveBubble.localScale = Vector3.zero;
			CloseBubbleCoroutine = null;
		}

		public void Close()
		{
			IsOpen = false;
			StopAllCoroutines();
			CloseBubbleCoroutine = null;
			if (DaveBubble != null)
				DaveBubble.localScale = Vector3.zero;
			if (crazyDave != null)
				crazyDave.gameObject.SetActive(false);
		}

		public void PrevPage()
		{
			if (ItemPages == null || ItemPages.Count < 2)
				return;

			CurrPage--;
			if (CarAnimator != null)
				CarAnimator.Play("CarReOpen", 0, 0f);
			StartCoroutine(WaitCarClose());
			PlayPageSound();
		}

		public void NextPage()
		{
			if (ItemPages == null || ItemPages.Count < 2)
				return;

			CurrPage++;
			if (CarAnimator != null)
				CarAnimator.Play("CarReOpen", 0, 0f);
			StartCoroutine(WaitCarClose());
			PlayPageSound();
		}

		private void PlayPageSound()
		{
			if (AudioManager.Instance == null ||
				GameManager.Instance == null ||
				GameManager.Instance.AudioConf == null ||
				GameManager.Instance.AudioConf.Hatchback_close == null)
				return;

			AudioManager.Instance.PlayEFAudio(
				GameManager.Instance.AudioConf.Hatchback_close,
				transform.position,
				isAll: true
			);
		}

		private IEnumerator WaitCarClose()
		{
			if (PrevBtn != null) PrevBtn.enabled = false;
			if (NextBtn != null) NextBtn.enabled = false;
			yield return new WaitForSeconds(0.6f);
			if (PrevBtn != null) PrevBtn.enabled = true;
			if (NextBtn != null) NextBtn.enabled = true;
		}

		public void UpdateMoneyBank(int money)
		{
			if (MoneyText != null)
				MoneyText.text = money.ToString();
		}

		public void DaveLoadInfo(string content)
		{
			if (DaveText != null)
				DaveText.text = content;
			if (crazyDave != null)
				crazyDave.StoreLongTalk();
			if (DaveBubble != null)
				DaveBubble.localScale = new Vector3(2f, 2f, 2f);
			if (CloseBubbleCoroutine != null)
			{
				StopCoroutine(CloseBubbleCoroutine);
				CloseBubbleCoroutine = null;
			}
		}

		public void GoodsMouseExit()
		{
			if (CloseBubbleCoroutine != null)
			{
				StopCoroutine(CloseBubbleCoroutine);
			}
			CloseBubbleCoroutine = StartCoroutine(WaitCloseBubble(2.5f));
		}

		private IEnumerator WaitCloseBubble(float time)
		{
			if (DaveBubble != null)
				DaveBubble.localScale = new Vector3(2f, 2f, 2f);
			yield return new WaitForSeconds(time);
			if (DaveBubble != null)
				DaveBubble.localScale = Vector3.zero;
			CloseBubbleCoroutine = null;
		}

		private IEnumerator DaveSmallTalk()
		{
			while (CameraControl.Instance != null &&
				CameraControl.Instance.transform.position.x == transform.position.x &&
				CameraControl.Instance.transform.position.y == transform.position.y &&
				crazyDave != null)
			{
				yield return new WaitForSeconds(12f);
				if (CameraControl.Instance == null || crazyDave == null || DaveText == null)
					yield break;

				if (CloseBubbleCoroutine == null)
				{
					if (Random.Range(0, 3) == 0)
						DaveText.text = "一起来吧！我疯掉了！！";
					else if (Random.Range(1, 3) == 1)
						DaveText.text = "我的价格很不可思议吧！！！";
					else
						DaveText.text = "我吃掉在地上的东西。";

					crazyDave.StoreShortTalk();
					CloseBubbleCoroutine = StartCoroutine(WaitCloseBubble(5f));
				}
			}
		}
	}
}
