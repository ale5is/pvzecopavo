using System.Collections;
using UnityEngine;

public partial class SetPanel
{

    public void QuickChat1Btn()
    {
        SendQuickChat(1);
    }

    public void QuickChat2Btn()
    {
        SendQuickChat(2);
    }

    public void QuickChat3Btn()
    {
        SendQuickChat(3);
    }

    public void SendQuickChat(int num)
    {
        if (!QuickChatLimit)
        {
            string text = "";

            switch (num)
            {
                case 1:
                    text = QuickChat1 != null ? QuickChat1.text : "";
                    break;

                case 2:
                    text = QuickChat2 != null ? QuickChat2.text : "";
                    break;

                case 3:
                    text = QuickChat3 != null ? QuickChat3.text : "";
                    break;

                default:
                    return;
            }

            if (!string.IsNullOrEmpty(text) &&
                ChatInput.Instance != null)
            {
                StartCoroutine(WaitLimit());

                ChatInput.Instance.SendMessageToAll(
                    text,
                    true
                );
            }
        }

        PlayButtonSound();
    }

    private IEnumerator WaitLimit()
    {
        QuickChatLimit = true;

        yield return QuickChatWait;

        QuickChatLimit = false;
    }

    public void OpenQuickChatBtn()
    {
        OpenQuickChat = !OpenQuickChat;

        SetCheck(
            OpenQChatBt,
            OpenQuickChat
        );

        PlayButtonSound();
    }
}
