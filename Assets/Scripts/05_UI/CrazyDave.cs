using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class CrazyDave : MonoBehaviour
{
	private Animator animator;

	private bool IsSpeak;

	private int LongTalkNum;

	private void Start()
	{
		animator = GetComponent<Animator>();
		if (animator == null)
			Debug.LogWarning("[CrazyDave] Missing Animator component.");
	}

	private void PlayDaveClip(AudioClip clip)
	{
		if (clip != null &&
			AudioManager.Instance != null &&
			GameManager.Instance != null &&
			GameManager.Instance.AudioConf != null)
		{
			AudioManager.Instance.PlayEFAudio(
				clip,
				base.transform.position
			);
		}
	}

	public void SpeakOver()
	{
		IsSpeak = false;
		if (animator != null)
			animator.SetInteger("Change", 0);
	}

	public void StoreOpneInit()
	{
		LongTalkNum = 0;
		IsSpeak = false;
		animator = GetComponent<Animator>();
		if (animator != null)
			animator.Play("enter", 0, 0f);
	}

	public void StoreLongTalk()
	{
		if (IsSpeak)
		{
			return;
		}
		if (animator == null ||
			GameManager.Instance == null ||
			GameManager.Instance.AudioConf == null)
		{
			return;
		}

		IsSpeak = true;
		animator.SetInteger("Change", Random.Range(1, 3));
		if (LongTalkNum == 0)
		{
			MyTool.RandomOne(new List<UnityAction>
			{
				() =>
				{
					PlayDaveClip(GameManager.Instance.AudioConf.CrazyDaveLong1);
				},
				() =>
				{
					PlayDaveClip(GameManager.Instance.AudioConf.CrazyDaveLong2);
				},
				() =>
				{
					PlayDaveClip(GameManager.Instance.AudioConf.CrazyDaveLong3);
				}
			});
		}
		LongTalkNum++;
		if (LongTalkNum == 3)
		{
			LongTalkNum = 0;
		}
	}

	public void StoreShortTalk()
	{
		if (!IsSpeak &&
			animator != null &&
			GameManager.Instance != null &&
			GameManager.Instance.AudioConf != null)
		{
			IsSpeak = true;
			animator.SetInteger("Change", Random.Range(1, 3));
			MyTool.RandomOne(new List<UnityAction>
			{
				() =>
				{
					PlayDaveClip(GameManager.Instance.AudioConf.CrazyDaveShort1);
				},
				() =>
				{
					PlayDaveClip(GameManager.Instance.AudioConf.CrazyDaveShort2);
				},
				() =>
				{
					PlayDaveClip(GameManager.Instance.AudioConf.CrazyDaveShort3);
				}
			});
		}
	}
}
