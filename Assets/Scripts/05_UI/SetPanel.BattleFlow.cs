using UnityEngine;

public partial class SetPanel
{

    private void SetGameSpeed()
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.isOnline)
            return;

        Time.timeScale = is2xSpeed ? 2f : 1f;
    }

    public void ShowPanel(bool show, bool battle)
    {
        isOpen = show;

        if (GameManager.Instance == null)
        {
            if (!show)
                gameObject.SetActive(false);
            return;
        }

        if (show)
            wasBattle = battle;

        PlayButtonSound();

        if (!show)
        {
            GameManager.Instance.SaveSetting();

            if (!GameManager.Instance.isOnline)
            {
                SetGameSpeed();

                if (wasBattle && AudioManager.Instance != null)
                    AudioManager.Instance.ResumeBgAudio();
            }

            SetActive(AllMoreOptionPage, false);
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);

        if (battle)
        {
            if (!GameManager.Instance.isOnline)
            {
                Time.timeScale = 0f;
                if (AudioManager.Instance != null)
                    AudioManager.Instance.StopBgAudio();

                if (AudioManager.Instance != null &&
                    GameManager.Instance.AudioConf != null &&
                    GameManager.Instance.AudioConf.Pause != null)
                {
                    AudioManager.Instance.PlayEFAudio(
                        GameManager.Instance.AudioConf.Pause,
                        transform.position,
                        true
                    );
                }
            }

            SetActive(X2Speed, !GameManager.Instance.isOnline);

            SetCheck(X2Speed, is2xSpeed);

            if (GameManager.Instance.isClient)
            {
                SetActive(ClientQuit, true);
                SetActive(BackMenu, false);
                SetActive(Restart, false);
            }
            else
            {
                SetActive(ClientQuit, false);
                SetActive(BackMenu, true);

                SetActive(
                    Restart,
                    LV.Instance != null && LV.Instance.CurrLVType != LVType.PvP
                );
            }

            SetActive(MoreOption, false);

            if (ContinueText != null) ContinueText.text = "Continuar";
            if (ContinueText2 != null) ContinueText2.text = "Continuar";
        }
        else
        {
            SetActive(X2Speed, false);
            SetActive(BackMenu, false);
            SetActive(MoreOption, true);
            SetActive(Restart, false);
            SetActive(ClientQuit, false);

            if (ContinueText != null) ContinueText.text = "Aceptar";
            if (ContinueText2 != null) ContinueText2.text = "Aceptar";

            if (!GameManager.Instance.isOnline)
                SetGameSpeed();
        }
    }

    public void LvReset()
    {
        is2xSpeed = false;
        Time.timeScale = 1f;
        SetCheck(X2Speed, false);
    }

    public void RestartScene()
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.isClient ||
            UIManager.Instance == null ||
            UIManager.Instance.ConfirmPanelPresentation == null ||
            LVManager.Instance == null)
            return;

        UIManager.Instance.ConfirmPanelPresentation.InitEvent(
            () =>
            {
                Time.timeScale = 1f;

                PlayButtonSound();

                if (LVManager.Instance != null)
                    LVManager.Instance.ReStartGame();
                CloseSetPanel();
            },
            "¿Reiniciar este nivel?",
            "¿Seguro que quieres reiniciar este nivel?",
            "",
            transform
        );
    }

    public void BackMainScene()
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.isClient ||
            UIManager.Instance == null ||
            UIManager.Instance.ConfirmPanelPresentation == null ||
            LVManager.Instance == null)
            return;

        string warn = "";

        if (LVManager.Instance.GameIsStart)
            warn = "*Esta versión no puede guardar el progreso actual*";

        UIManager.Instance.ConfirmPanelPresentation.InitEvent(
            () =>
            {
                Time.timeScale = 1f;

                PlayButtonSound();

                if (LVManager.Instance != null)
                    LVManager.Instance.QuitBattleGame();
                CloseSetPanel();
            },
            "¿Volver al menú principal?",
            "¿Seguro que quieres volver al menú principal?",
            warn,
            transform
        );
    }

    public void DoClientQuit()
    {
        if (GameManager.Instance == null ||
            !GameManager.Instance.isClient ||
            OnlineNetworkClient.Instance == null)
            return;

        OnlineNetworkClient.Instance.CloseClient();
        CloseSetPanel();
    }

    public void CloseSetPanel()
    {
        ShowPanel(false, wasBattle);
    }

    public void XSpeedButton()
    {
        if (GameManager.Instance == null || GameManager.Instance.isOnline)
            return;

        is2xSpeed = !is2xSpeed;

        SetCheck(
            X2Speed,
            is2xSpeed
        );

        PlayButtonSound();
    }
}
