using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

public partial class ChatInput : MonoBehaviour
{
	public static ChatInput Instance;

    [NonSerialized] private ISeedBankCommandContext seedBankCommandContext;

	private IChatInputPresentation presentation;
	private InputField InputField => presentation != null ? presentation.InputField : null;
	private CanvasGroup inputCanvasGroup;

	private List<string> oldChat = new List<string>();

	private int oldChatIndex;

	private bool OpenCmdFirst;

	private volatile bool testCpuLoopRunning;
	private Thread testCpuLoopThread;

	private int OldChatIndex
	{
		get
		{
			return oldChatIndex;
		}
		set
		{
			if (value < oldChat.Count && value >= 0)
			{
				oldChatIndex = value;
			}
		}
	}

	private void Awake()
	{
		Instance = this;
		IChatInputPresentation[] providers = GetComponents<MonoBehaviour>()
			.OfType<IChatInputPresentation>().ToArray();
		if (providers.Length > 1)
			Debug.LogError("[ChatInput] Expected exactly one ChatInput presentation provider on this GameObject.", this);
		else if (providers.Length == 1)
			presentation = providers[0];
		ResolveInputVisibility();
		SetInputVisible(UIManager.Instance != null && UIManager.Instance.IsChatBoxOpen);
		BindSeedBankCommandContext(SeedBankCommandContextRegistry.Current);
	}

	private void ResolveInputVisibility()
	{
		if (InputField == null)
			return;

		inputCanvasGroup = InputField.GetComponent<CanvasGroup>();
		if (inputCanvasGroup == null)
			inputCanvasGroup = InputField.gameObject.AddComponent<CanvasGroup>();
	}

	private void SetInputVisible(bool visible)
	{
		if (inputCanvasGroup == null)
			ResolveInputVisibility();
		if (inputCanvasGroup == null)
			return;

		inputCanvasGroup.alpha = visible ? 1f : 0f;
		inputCanvasGroup.interactable = visible;
		inputCanvasGroup.blocksRaycasts = visible;
	}

	private void OnDestroy()
	{
		testCpuLoopRunning = false;
		seedBankCommandContext = null;
		presentation = null;
		if (ReferenceEquals(Instance, this))
			Instance = null;
	}

    public void BindSeedBankCommandContext(ISeedBankCommandContext context)
    {
        seedBankCommandContext = context;
    }

    public void UnbindSeedBankCommandContext(ISeedBankCommandContext context)
    {
        if (ReferenceEquals(seedBankCommandContext, context))
            seedBankCommandContext = null;
    }

	public void FocusInputField()
	{
		if (InputField == null)
			return;

		SetInputVisible(true);
		InputField.ActivateInputField();
		InputField.MoveTextEnd(false);
	}

	public void HideInputField()
	{
		if (InputField != null)
			InputField.DeactivateInputField();
		SetInputVisible(false);
	}

	private void Update()
	{
		if (UIManager.Instance == null || !UIManager.Instance.IsChatBoxOpen || InputField == null)
		{
			return;
		}
		if (InputCompat.GetKeyDown(KeyCode.KeypadEnter) || InputCompat.GetKeyDown(KeyCode.Return))
		{
			SendContent();
		}
		if (InputCompat.GetKeyDown(KeyCode.UpArrow))
		{
			OldChatIndex--;
			if (oldChat.Count > 0)
			{
				InputField.text = oldChat[OldChatIndex];
			}
			InputField.MoveTextEnd(shift: false);
		}
		else if (InputCompat.GetKeyDown(KeyCode.DownArrow))
		{
			OldChatIndex++;
			if (oldChat.Count > 0)
			{
				InputField.text = oldChat[OldChatIndex];
			}
			InputField.MoveTextEnd(shift: false);
		}
	}

	public void ResetAllCmd()
	{
		PlayerManager.Instance.SunInfinite = false;
		PlayerManager.Instance.EnableCreate = false;
		if (seedBankCommandContext != null)
			seedBankCommandContext.IsNoCooldown = false;
		PlantManager.Instance.PlantInvincible = false;
		ZombieManager.Instance.ZombieInvincible = false;
		PlantManager.Instance.PlantDontSleep = false;
		LVManager.Instance.LvDontFail = false;
		SkyManager.Instance.DayLightCycle = true;
		SkyManager.Instance.SunAutoCollect = false;
		if (PlayerManager.Instance.IsDebug)
		{
			PlayerManager.Instance.SunInfinite = true;
				if (seedBankCommandContext != null)
					seedBankCommandContext.IsNoCooldown = true;
			LVManager.Instance.LvDontFail = true;
			PlantManager.Instance.PlantDontSleep = true;
		}
	}

	public void SendContent()
	{
		if (InputField == null)
		{
			if (UIManager.Instance != null)
				UIManager.Instance.IsChatBoxOpen = false;
			return;
		}

		if (InputField.text != "")
		{
			if (InputField.text.IndexOf("/") == 0)
			{
				Command(InputField.text);
			}
			else
			{
				SendMessageToAll(InputField.text, needName: true);
			}
			if (oldChat.Count > 20)
			{
				oldChat.Remove(oldChat[0]);
			}
			if (oldChat.Count == 0)
			{
				oldChat.Add(InputField.text);
			}
			if (oldChat.Count > 0 && oldChat[oldChat.Count - 1] != InputField.text)
			{
				oldChat.Add(InputField.text);
			}
		}
		UIManager.Instance.IsChatBoxOpen = false;
	}

	public void SlashOpen()
	{
		StartCoroutine(Slash());
	}

	private IEnumerator Slash()
	{
		yield return new WaitForFixedUpdate();
		InputField.text = "/";
		InputField.MoveTextEnd(shift: false);
	}

	public void ClearInput()
	{
		if (InputField != null)
			InputField.text = "";
		oldChatIndex = oldChat.Count;
	}

	public void SendMessageToAll(string content, bool needName)
	{
		string text = content;
		if (needName)
		{
			text = "<" + GameManager.Instance.LocalPlayerSave.playerName + ">" + content;
		}
		AddMessage(text);
		if (GameManager.Instance.isServer)
		{
			OnlineNetworkServer.Instance.SendChatMsg(text);
		}
		if (GameManager.Instance.isClient)
		{
			OnlineNetworkClient.Instance.SendChatMsg(text);
		}
	}

	public void AddMessage(string content)
	{
		UIManager.Instance.ChatTextHistoryPresentation.InputContent(content);
		UIManager.Instance.OutChatMessagePresentation.InputContent(content);
	}

	public void AddMessage(string content, Color32 color)
	{
		UIManager.Instance.ChatTextHistoryPresentation.InputContent(content, color);
		UIManager.Instance.OutChatMessagePresentation.InputContent(content, color);
	}

	private void Command(string InputText)
	{
		try
		{
			ParsedChatCommand parsed = ChatCommandParser.Parse(InputText);
			string[] array = parsed.Arguments;
			switch (parsed.Kind)
			{
			case ChatCommandKind.Test:
				TestCommand(array);
				break;
			case ChatCommandKind.Sun:
				SunCommand(array);
				break;
			case ChatCommandKind.Summon:
				CommandError("Summon暂不可用");
				break;
			case ChatCommandKind.Time:
				TimeCommand(array);
				break;
			case ChatCommandKind.Cooldown:
				CDCommand(array);
				break;
			case ChatCommandKind.Weather:
				WeatherCommand(array);
				break;
			case ChatCommandKind.Fill:
				FillCommand(array);
				break;
			case ChatCommandKind.Message:
				MsgCommand(array);
				break;
			case ChatCommandKind.Kick:
				KickCommand(array);
				break;
			case ChatCommandKind.Kill:
				KillCommand(array);
				break;
			case ChatCommandKind.GameRule:
				GameruleCommand(array);
				break;
			case ChatCommandKind.Win:
				WinCommand(array);
				break;
			case ChatCommandKind.Card:
				CardCommand(array);
				break;
			case ChatCommandKind.Open:
				OpenCommand(array);
				break;
			case ChatCommandKind.Money:
				MoneyCommand(array);
				break;
			case ChatCommandKind.Unlock:
				UnLockCmd(array);
				break;
			case ChatCommandKind.Create:
				CreateCmd(array);
				break;
			default:
				CommandError();
				break;
			}
		}
		catch
		{
			CommandError();
		}
	}


















	private void CommandError(string content = "")
	{
		if (content == "")
		{
			AddMessage("请输入正确的命令", new Color32(byte.MaxValue, 0, 0, byte.MaxValue));
		}
		else
		{
			AddMessage(content, new Color32(byte.MaxValue, 0, 0, byte.MaxValue));
		}
	}
}
