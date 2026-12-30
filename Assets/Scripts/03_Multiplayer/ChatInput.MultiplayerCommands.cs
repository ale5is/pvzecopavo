using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

public partial class ChatInput
{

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
}
