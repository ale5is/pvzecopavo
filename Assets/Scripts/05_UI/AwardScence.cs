using UnityEngine;
using UnityEngine.Events;

public class AwardScence : MonoBehaviour
{
	public static AwardScence Instance;

	public Transform AwardPos;

	public Transform BtnLight;

	public TextMesh Title;

	public TextMesh TitleShadow;

	public TextMesh ItemName;

	public TextMesh Content;

	private Booty Booty;

	private UnityAction ContinueEvent;

	private bool isContinuing;

	private void Awake()
	{
		Instance = this;
		AwardPresentationState.ApplyTo(this);
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	public void LoadText(string title, string itemName, string cont)
	{
		AwardPresentationState.SetText(title, itemName, cont);
	}

	internal void ApplyText(string title, string itemName, string cont)
	{
		Title.text = title;
		TitleShadow.text = title;
		ItemName.text = itemName;
		Content.text = cont;
	}

	public void JumpTo(Booty booty, UnityAction action)
	{
		isContinuing = false;
		ContinueEvent = action;

		if (Booty != null)
		{
			Booty.DestroyThis();
		}
		BtnLight.localScale = Vector3.zero;
		CameraControl.Instance.SetPosition(base.transform.position);
		if (booty != null)
		{
			Booty = booty;
			booty.StartShow();
			booty.StopAllCoroutines();
			booty.transform.position = AwardPos.position;
			booty.transform.localScale = new Vector3(1.5f, 1.5f);
		}
		AudioManager.Instance.PlayBgAudio(BgmType.ZenGarden);
	}

	private void OnMouseEnter()
	{
		if (!MyTool.IsPointerOverGameObject())
		{
			BtnLight.localScale = Vector3.one;
		}
	}

	private void OnMouseExit()
	{
		BtnLight.localScale = Vector3.zero;
	}

	private void OnMouseDown()
	{
		if (MyTool.IsPointerOverGameObject() || isContinuing)
		{
			return;
		}
		AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.ButtonClick, base.transform.position, isAll: true);
		if (!GameManager.Instance.isClient)
		{
			isContinuing = true;
			UnityAction callback = ContinueEvent;
			ContinueEvent = null;

			if (callback == null)
			{
				if (LVManager.Instance != null)
					LVManager.Instance.QuitBattleGame();
			}
			else
			{
				callback();
			}
		}
	}
}

/// <summary>
/// Keeps reward copy independent from the optional award presentation scene.
/// Gameplay and network code can prepare the text before the scene is loaded.
/// </summary>
public static class AwardPresentationState
{
	private static bool hasText;
	private static string title;
	private static string itemName;
	private static string content;

	public static void SetText(string newTitle, string newItemName, string newContent)
	{
		hasText = true;
		title = newTitle ?? string.Empty;
		itemName = newItemName ?? string.Empty;
		content = newContent ?? string.Empty;

		if (AwardScence.Instance != null)
			AwardScence.Instance.ApplyText(title, itemName, content);
	}

	public static void ApplyTo(AwardScence scene)
	{
		if (hasText && scene != null)
			scene.ApplyText(title, itemName, content);
	}

	public static void GetText(out string currentTitle, out string currentItemName, out string currentContent)
	{
		currentTitle = hasText ? title : string.Empty;
		currentItemName = hasText ? itemName : string.Empty;
		currentContent = hasText ? content : string.Empty;
	}
}
