using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

public class ChatInput : MonoBehaviour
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

	private void TestCommand(string[] str)
	{
		if (!PlayerManager.Instance.IsDebug)
		{
			CommandError();
		}
		else if (str[1].ToLower() == "a")
		{
			for (int i = 0; i < MapManager.Instance.mapList.Count; i++)
			{
				MapManager.Instance.mapList[i].DisplayGridSelector();
			}
				testCpuLoopRunning = false;
		}
		else if (str[1].ToLower() == "b")
		{
				if (testCpuLoopThread != null && testCpuLoopThread.IsAlive)
					return;
				testCpuLoopRunning = true;
				testCpuLoopThread = new Thread(() =>
			{
					while (testCpuLoopRunning)
				{
						Thread.SpinWait(1);
				}
				Debug.Log("Over");
				})
				{
					IsBackground = true,
					Name = "ChatInput.DebugCpuLoop"
				};
				testCpuLoopThread.Start();
		}
		else
		{
			CommandError();
		}
	}

	private void CreateCmd(string[] str)
	{
		if (GameManager.Instance.isClient)
		{
			CommandError("无指令使用权限");
			return;
		}
		if (!GameManager.Instance.LocalPlayerSave.CmdEnable)
		{
			CommandError("指令未启用，无法使用，请输入/open来启用指令");
			return;
		}
		if (!LVManager.Instance.InGame || CreatePanel.Instance.IsCustomMode)
		{
			CommandError("游戏未开始无法使用该指令");
			return;
		}
		PlayerManager.Instance.EnableCreate = !PlayerManager.Instance.EnableCreate;
		if (PlayerManager.Instance.EnableCreate)
		{
			AddMessage("创造面板已开启", new Color32(123, 123, 123, byte.MaxValue));
		}
		else
		{
			AddMessage("创造面板已关闭", new Color32(123, 123, 123, byte.MaxValue));
		}
	}

	private void UnLockCmd(string[] str)
	{
		if (GameManager.Instance.isClient)
		{
			CommandError("无指令使用权限");
		}
		else if (!GameManager.Instance.LocalPlayerSave.CmdEnable)
		{
			CommandError("指令未启用，无法使用，请输入/open来启用指令");
		}
		else if (LVManager.Instance.InGame)
		{
			CommandError("游戏已开始无法使用该指令");
		}
		else if (str[1].ToLower() == "plant")
		{
			foreach (PlantType value in Enum.GetValues(typeof(PlantType)))
			{
				GameManager.Instance.AddNewPlant(value);
			}
			GameManager.Instance.SaveUserInfo();
			AddMessage("植物已全部解锁", new Color32(123, 123, 123, byte.MaxValue));
		}
		else if (str[1].ToLower() == "level")
		{
			for (int i = 0; i < GameManager.Instance.CurrLvSeries.LvSaves.Count; i++)
			{
				if (GameManager.Instance.CurrLvSeries.LvSaves[i].PassNum <= 0)
				{
					GameManager.Instance.CurrLvSeries.LvSaves[i].PassNum = 1;
				}
			}
			for (int j = 0; j < GameManager.Instance.CurrLvSeries.LvSavesMiniGame.Count; j++)
			{
				if (GameManager.Instance.CurrLvSeries.LvSavesMiniGame[j].PassNum <= 0)
				{
					GameManager.Instance.CurrLvSeries.LvSavesMiniGame[j].PassNum = 1;
				}
			}
			for (int k = 0; k < GameManager.Instance.CurrLvSeries.LvSavesPuzzle.Count; k++)
			{
				if (GameManager.Instance.CurrLvSeries.LvSavesPuzzle[k].PassNum <= 0)
				{
					GameManager.Instance.CurrLvSeries.LvSavesPuzzle[k].PassNum = 1;
				}
			}
			GameManager.Instance.SaveLvInfo(saveCurrLv: false);
			AddMessage("当前系列关卡已全部解锁", new Color32(123, 123, 123, byte.MaxValue));
		}
		else if (str[1].ToLower() == "other")
		{
			GameManager.Instance.LocalPlayerSave.StoreLvl = 2;
			GameManager.Instance.LocalPlayerSave.SwampOpen = true;
			GameManager.Instance.LocalPlayerSave.AlmanacUnLock = true;
			GameManager.Instance.LocalPlayerSave.ShovelUnLock = true;
			GameManager.Instance.SaveUserInfo();
			StartSceneManager.Instance.LoadStartScence(PlayAnim: false);
			AddMessage("商店图鉴沼泽已全部解锁", new Color32(123, 123, 123, byte.MaxValue));
		}
		else
		{
			CommandError();
		}
	}

	private void SunCommand(string[] str)
	{
		if (GameManager.Instance.isClient)
		{
			CommandError("无指令使用权限");
		}
		else if (!GameManager.Instance.LocalPlayerSave.CmdEnable)
		{
			CommandError("指令未启用，无法使用，请输入/open来启用指令");
		}
		else if (!LVManager.Instance.InGame || CreatePanel.Instance.IsCustomMode)
		{
			CommandError("游戏未开始无法使用该指令");
		}
		else if (str[1].ToLower() == "set")
		{
			if (int.TryParse(str[2], out var result) && result >= 0)
			{
				PlayerManager.Instance.SetSunNum(result, isSun: true, null);
				PlayerManager.Instance.SetSunNum(result, isSun: false, null);
			}
			else
			{
				CommandError();
			}
		}
		else if (str[1].ToLower() == "add")
		{
			if (int.TryParse(str[2], out var result2))
			{
				PlayerManager.Instance.AddSunNum(result2, isSun: true, null);
				PlayerManager.Instance.AddSunNum(result2, isSun: false, null);
			}
			else
			{
				CommandError();
			}
		}
		else if (str[1].ToLower() == "infinite")
		{
			PlayerManager.Instance.SunInfinite = !PlayerManager.Instance.SunInfinite;
			CreatePanel.Instance.RefreshNormalPage();
			if (GameManager.Instance.isServer)
			{
				OnlineNetworkServer.Instance.SendCommandBag();
			}
			if (PlayerManager.Instance.SunInfinite)
			{
				AddMessage("无限阳光已开启", new Color32(123, 123, 123, byte.MaxValue));
			}
			else
			{
				AddMessage("无限阳光已关闭", new Color32(123, 123, 123, byte.MaxValue));
			}
		}
		else if (str[1].ToLower() == "auto")
		{
			SkyManager.Instance.SunAutoCollect = !SkyManager.Instance.SunAutoCollect;
			if (SkyManager.Instance.SunAutoCollect)
			{
				AddMessage("阳光收集已开启", new Color32(123, 123, 123, byte.MaxValue));
			}
			else
			{
				AddMessage("阳光收集已关闭", new Color32(123, 123, 123, byte.MaxValue));
			}
		}
		else
		{
			CommandError();
		}
	}

	private void SummonCommand(string[] str)
	{
		int result;
		int result2;
		if (GameManager.Instance.isClient)
		{
			CommandError("无指令使用权限");
		}
		else if (!GameManager.Instance.LocalPlayerSave.CmdEnable)
		{
			CommandError("指令未启用，无法使用，请输入/open来启用指令");
		}
		else if (!LVManager.Instance.InGame)
		{
			CommandError("游戏未开始无法使用该指令");
		}
		else if (int.TryParse(str[1], out result) && int.TryParse(str[2], out result2))
		{
			if (str.Length > 3 && int.TryParse(str[3], out var result3))
			{
				Grid grid = null;
				List<Grid> gridList = CameraControl.Instance.CurrMap.GridList;
				for (int i = 0; i < gridList.Count; i++)
				{
					if (gridList[i].Point.x == result2 - 1 && gridList[i].Point.y == result3 - 1)
					{
						grid = gridList[i];
					}
				}
				if (grid != null)
				{
					ZombieManager.Instance.SummonZombie(result, grid);
				}
			}
			else
			{
				ZombieManager.Instance.SummonZombie(result, result2 - 1, CameraControl.Instance.transform.position);
			}
		}
		else
		{
			CommandError();
		}
	}

	private void TimeCommand(string[] str)
	{
		if (GameManager.Instance.isClient)
		{
			CommandError("无指令使用权限");
		}
		else if (!GameManager.Instance.LocalPlayerSave.CmdEnable)
		{
			CommandError("指令未启用，无法使用，请输入/open来启用指令");
		}
		else if (!LVManager.Instance.InGame)
		{
			CommandError("游戏未开始无法使用该指令");
		}
		else if (str[1].ToLower() == "set")
		{
			if (int.TryParse(str[2], out var result))
			{
				SkyManager.Instance.DirectSetTime(result);
			}
			else if (str[2].ToLower() == "day")
			{
				SkyManager.Instance.DirectSetTime(480);
			}
			else if (str[2].ToLower() == "night")
			{
				SkyManager.Instance.DirectSetTime(1200);
			}
			else
			{
				CommandError();
			}
		}
		else
		{
			CommandError();
		}
	}

	private void CDCommand(string[] str)
	{
		if (GameManager.Instance.isClient)
		{
			CommandError("无指令使用权限");
		}
		else if (!GameManager.Instance.LocalPlayerSave.CmdEnable)
		{
			CommandError("指令未启用，无法使用，请输入/open来启用指令");
		}
		else if (!LVManager.Instance.InGame || CreatePanel.Instance.IsCustomMode)
		{
			CommandError("游戏未开始无法使用该指令");
		}
		else if (str[1].ToLower() == "clear")
		{
			if (seedBankCommandContext == null)
			{
				CommandError();
				return;
			}
			seedBankCommandContext.ClearAllCooldowns();
			AddMessage("已清除自己的CD", new Color32(123, 123, 123, byte.MaxValue));
		}
		else if (str[1].ToLower() == "infinite")
		{
			if (seedBankCommandContext == null)
			{
				CommandError();
				return;
			}
			seedBankCommandContext.IsNoCooldown = !seedBankCommandContext.IsNoCooldown;
			CreatePanel.Instance.RefreshNormalPage();
			if (GameManager.Instance.isServer)
			{
				OnlineNetworkServer.Instance.SendCommandBag();
			}
			if (seedBankCommandContext.IsNoCooldown)
			{
				AddMessage("无CD已开启", new Color32(123, 123, 123, byte.MaxValue));
				seedBankCommandContext.ClearAllCooldowns();
			}
			else
			{
				AddMessage("无CD已关闭", new Color32(123, 123, 123, byte.MaxValue));
			}
		}
		else
		{
			CommandError();
		}
	}

	private void WeatherCommand(string[] str)
	{
		if (GameManager.Instance.isClient)
		{
			CommandError("无指令使用权限");
		}
		else if (!GameManager.Instance.LocalPlayerSave.CmdEnable)
		{
			CommandError("指令未启用，无法使用，请输入/open来启用指令");
		}
		else if (!LVManager.Instance.InGame || CreatePanel.Instance.IsCustomMode)
		{
			CommandError("游戏未开始无法使用该指令");
		}
		else if (SkyManager.Instance.SnowScale > 0)
		{
			CommandError("目前无法使用该指令");
		}
		else if (str[1].ToLower() == "clear")
		{
			SkyManager.Instance.ClearAllWeather(isDirect: false);
			AddMessage("天气更换为晴天", new Color32(123, 123, 123, byte.MaxValue));
		}
		else if (str[1].ToLower() == "rain")
		{
			SkyManager.Instance.SetRainScale(10, isDirect: false);
			AddMessage("天气更换为雨天", new Color32(123, 123, 123, byte.MaxValue));
		}
		else if (str[1].ToLower() == "thunder")
		{
			SkyManager.Instance.SetRainScale(10, isDirect: false);
			SkyManager.Instance.IsThunder = true;
			AddMessage("天气更换为雷雨天", new Color32(123, 123, 123, byte.MaxValue));
		}
		else
		{
			CommandError();
		}
	}

	private void FillCommand(string[] str)
	{
		int result;
		if (GameManager.Instance.isClient)
		{
			CommandError("无指令使用权限");
		}
		else if (!GameManager.Instance.LocalPlayerSave.CmdEnable)
		{
			CommandError("指令未启用，无法使用，请输入/open来启用指令");
		}
		else if (!LVManager.Instance.InGame || CreatePanel.Instance.IsCustomMode)
		{
			CommandError("游戏未开始无法使用该指令");
		}
		else if (int.TryParse(str[1], out result))
		{
				if (seedBankCommandContext == null)
				{
					CommandError();
					return;
				}
				PlantType cardType = SeedChooser.Instance.GetCardType(result);
				if (cardType != PlantType.Nope && CameraControl.Instance.CurrMap != null)
				{
					if (int.TryParse(str[2], out var result2) && int.TryParse(str[3], out var result3) && int.TryParse(str[4], out var result4) && int.TryParse(str[5], out var result5))
					{
						int num = 0;
						List<Grid> gridList = CameraControl.Instance.CurrMap.GridList;
						int num2 = ((result2 < result4) ? result2 : result4);
						int num3 = ((result2 > result4) ? result2 : result4);
						int num4 = ((result3 < result5) ? result3 : result5);
						int num5 = ((result3 > result5) ? result3 : result5);
						for (int i = 0; i < gridList.Count; i++)
						{
							if (gridList[i].Point.x >= num2 - 1 && gridList[i].Point.x < num3 && gridList[i].Point.y >= num4 - 1 && gridList[i].Point.y < num5)
							{
								PlantBase newPlant = PlantManager.Instance.GetNewPlant(cardType);
								if (seedBankCommandContext.CheckPlant(newPlant, gridList[i], -2, null))
								{
									if (seedBankCommandContext.PlantConfirm(newPlant, gridList[i], -2, 0, null))
										num++;
									else if (newPlant != null)
										UnityEngine.Object.Destroy(newPlant.gameObject);
								}
								else
								{
									UnityEngine.Object.Destroy(newPlant.gameObject);
								}
							}
						}
						AddMessage("已种植" + num + "个植物", new Color32(123, 123, 123, byte.MaxValue));
					}
					else
					{
						CommandError();
					}
				}
				else
				{
					CommandError();
				}
		}
		else
		{
			CommandError();
		}
	}

	private void MsgCommand(string[] str)
	{
		if (str.Length > 2)
		{
			if (GameManager.Instance.isServer)
			{
				OnlineNetworkServer.Instance.SendPrivateChatMsg(str[1], str[2], GameManager.Instance.LocalPlayerSave.playerName);
			}
			if (GameManager.Instance.isClient)
			{
				OnlineNetworkClient.Instance.SendPrivateChatMsg(str[1], str[2]);
			}
			string content = "你悄悄对玩家" + str[1] + "说:" + str[2];
			AddMessage(content, new Color32(123, 123, 123, byte.MaxValue));
		}
		else
		{
			CommandError();
		}
	}

	private void KickCommand(string[] str)
	{
		if (GameManager.Instance.isClient)
		{
			CommandError("无指令使用权限");
		}
		else if (GameManager.Instance.isServer)
		{
			OnlineNetworkServer.Instance.KickPlayer(str[1]);
		}
	}

	private void WinCommand(string[] str)
	{
		if (GameManager.Instance.isClient)
		{
			CommandError("无指令使用权限");
			return;
		}
		if (!GameManager.Instance.LocalPlayerSave.CmdEnable)
		{
			CommandError("指令未启用，无法使用，请输入/open来启用指令");
			return;
		}
		if (!LVManager.Instance.InGame || CreatePanel.Instance.IsCustomMode)
		{
			CommandError("游戏未开始无法使用该指令");
			return;
		}
		LVManager.Instance.SpawnBooty(new Vector3(CameraControl.Instance.transform.position.x, CameraControl.Instance.transform.position.y, 0f));
		if (LVManager.Instance.OnlyBooty != null)
		{
			LVManager.Instance.OnlyBooty.CollectBooty();
		}
	}

	private void CardCommand(string[] str)
	{
		int result;
		int result2;
		if (GameManager.Instance.isClient)
		{
			CommandError("无指令使用权限");
		}
		else if (!GameManager.Instance.LocalPlayerSave.CmdEnable)
		{
			CommandError("指令未启用，无法使用，请输入/open来启用指令");
		}
		else if (GameManager.Instance.isOnline)
		{
			CommandError("多人暂不可用");
		}
		else if (int.TryParse(str[1], out result) && int.TryParse(str[2], out result2))
		{
			if (seedBankCommandContext == null)
			{
				CommandError();
				return;
			}
			seedBankCommandContext.ChangeCard(result2, result);
		}
		else
		{
			CommandError();
		}
	}

	private void KillCommand(string[] str)
	{
		if (GameManager.Instance.isClient)
		{
			CommandError("无指令使用权限");
		}
		else if (!GameManager.Instance.LocalPlayerSave.CmdEnable)
		{
			CommandError("指令未启用，无法使用，请输入/open来启用指令");
		}
		else if (!LVManager.Instance.InGame || CreatePanel.Instance.IsCustomMode)
		{
			CommandError("游戏未开始无法使用该指令");
		}
		else if (str[1].ToLower() == "plant")
		{
			if (str[2].ToLower() == "all")
			{
				AddMessage("已杀死" + PlantManager.Instance.plants.Count + "个植物", new Color32(123, 123, 123, byte.MaxValue));
				PlantManager.Instance.KillAllPlant();
			}
			else if (str[2].ToLower() == "there")
			{
				AddMessage("已杀死" + PlantManager.Instance.ClearMapPlant(CameraControl.Instance.CurrMap) + "个植物", new Color32(123, 123, 123, byte.MaxValue));
			}
			else
			{
				CommandError();
			}
		}
		else if (str[1].ToLower() == "zombie")
		{
			if (str[2].ToLower() == "all")
			{
				AddMessage("已杀死" + ZombieManager.Instance.BigHurtAllZombie() + "个僵尸", new Color32(123, 123, 123, byte.MaxValue));
			}
			else if (str[2].ToLower() == "there")
			{
				AddMessage("已杀死" + ZombieManager.Instance.BigHurtMapZombie(CameraControl.Instance.CurrMap) + "个僵尸", new Color32(123, 123, 123, byte.MaxValue));
			}
			else
			{
				CommandError();
			}
		}
		else
		{
			CommandError();
		}
	}

	private void GameruleCommand(string[] str)
	{
		if (GameManager.Instance.isClient)
		{
			CommandError("无指令使用权限");
		}
		else if (!GameManager.Instance.LocalPlayerSave.CmdEnable)
		{
			CommandError("指令未启用，无法使用，请输入/open来启用指令");
		}
		else if (!LVManager.Instance.InGame || CreatePanel.Instance.IsCustomMode)
		{
			CommandError("游戏未开始无法使用该指令");
		}
		else if (str[1].ToLower() == "plantinvincible")
		{
			PlantManager.Instance.PlantInvincible = !PlantManager.Instance.PlantInvincible;
			CreatePanel.Instance.RefreshNormalPage();
			if (GameManager.Instance.isServer)
			{
				OnlineNetworkServer.Instance.SendCommandBag();
			}
			if (PlantManager.Instance.PlantInvincible)
			{
				AddMessage("植物无敌已开启", new Color32(123, 123, 123, byte.MaxValue));
			}
			else
			{
				AddMessage("植物无敌已关闭", new Color32(123, 123, 123, byte.MaxValue));
			}
		}
		else if (str[1].ToLower() == "zombieinvincible")
		{
			ZombieManager.Instance.ZombieInvincible = !ZombieManager.Instance.ZombieInvincible;
			CreatePanel.Instance.RefreshNormalPage();
			if (GameManager.Instance.isServer)
			{
				OnlineNetworkServer.Instance.SendCommandBag();
			}
			if (ZombieManager.Instance.ZombieInvincible)
			{
				AddMessage("僵尸无敌已开启", new Color32(123, 123, 123, byte.MaxValue));
			}
			else
			{
				AddMessage("僵尸无敌已关闭", new Color32(123, 123, 123, byte.MaxValue));
			}
		}
		else if (str[1].ToLower() == "plantdontsleep")
		{
			PlantManager.Instance.PlantDontSleep = !PlantManager.Instance.PlantDontSleep;
			CreatePanel.Instance.RefreshNormalPage();
			if (PlantManager.Instance.PlantDontSleep)
			{
				AddMessage("植物不睡觉已开启", new Color32(123, 123, 123, byte.MaxValue));
			}
			else
			{
				AddMessage("植物不睡觉已关闭", new Color32(123, 123, 123, byte.MaxValue));
			}
		}
		else if (str[1].ToLower() == "dontfail")
		{
			LVManager.Instance.LvDontFail = !LVManager.Instance.LvDontFail;
			if (LVManager.Instance.LvDontFail)
			{
				AddMessage("关卡不失败已开启", new Color32(123, 123, 123, byte.MaxValue));
			}
			else
			{
				AddMessage("关卡不失败已关闭", new Color32(123, 123, 123, byte.MaxValue));
			}
		}
		else if (str[1].ToLower() == "daylightcycle")
		{
			SkyManager.Instance.DayLightCycle = !SkyManager.Instance.DayLightCycle;
			CreatePanel.Instance.RefreshDayCycle();
			if (GameManager.Instance.isServer)
			{
				OnlineNetworkServer.Instance.SendCommandBag();
			}
			if (SkyManager.Instance.DayLightCycle)
			{
				AddMessage("日夜循环已开启", new Color32(123, 123, 123, byte.MaxValue));
			}
			else
			{
				AddMessage("日夜循环已关闭", new Color32(123, 123, 123, byte.MaxValue));
			}
		}
		else
		{
			CommandError();
		}
	}

	private void OpenCommand(string[] str)
	{
		if (GameManager.Instance.isClient)
		{
			CommandError("无指令使用权限");
		}
		else if (GameManager.Instance.isOnline)
		{
			CommandError("多人游戏中无法使用");
		}
		else if (GameManager.Instance.LocalPlayerSave.CmdEnable)
		{
			CommandError("指令已启用，无法关闭");
		}
		else if (!OpenCmdFirst)
		{
			OpenCmdFirst = true;
			AddMessage("再次输入/open确认启用指令。该存档开启后将无法关闭，指令启用与指令未启用的存档将无法联机！", new Color32(byte.MaxValue, 0, 0, byte.MaxValue));
		}
		else
		{
			GameManager.Instance.LocalPlayerSave.CmdEnable = true;
			GameManager.Instance.SaveUserInfo();
			AddMessage("指令已启用", new Color32(123, 123, 123, byte.MaxValue));
		}
	}

	private void MoneyCommand(string[] str)
	{
		if (GameManager.Instance.isClient)
		{
			CommandError("无指令使用权限");
		}
		else if (!GameManager.Instance.LocalPlayerSave.CmdEnable)
		{
			CommandError("指令未启用，无法使用，请输入/open来启用指令");
		}
		else if (str[1].ToLower() == "set")
		{
			if (int.TryParse(str[2], out var result) && result >= 0)
			{
				PlayerManager.Instance.Money = result;
				AddMessage("金钱已更改", new Color32(123, 123, 123, byte.MaxValue));
			}
			else
			{
				CommandError();
			}
		}
		else if (str[1].ToLower() == "add")
		{
			if (int.TryParse(str[2], out var result2))
			{
				result2 = Mathf.Abs(result2);
				PlayerManager.Instance.Money += result2;
				AddMessage("金钱已增加", new Color32(123, 123, 123, byte.MaxValue));
			}
			else
			{
				CommandError();
			}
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
