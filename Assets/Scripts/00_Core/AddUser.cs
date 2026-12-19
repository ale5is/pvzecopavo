using System.Collections;
using System.IO;
using System.Linq;
using SaveClass;
using UnityEngine;
using UnityEngine.UI;

public class AddUser : MonoBehaviour
{
    private IAddUserPresentation presentation;
    private InputField inputField => presentation != null ? presentation.InputField : null;
    private Text Errortext => presentation != null ? presentation.ErrorText : null;

    private Coroutine ErrortextCoroutine;

    private bool CanCancel;

    private void Awake()
    {
        IAddUserPresentation[] providers = GetComponents<MonoBehaviour>()
            .OfType<IAddUserPresentation>().ToArray();
        if (providers.Length > 1)
        {
            Debug.LogError("[AddUser] Expected exactly one AddUser presentation provider on this GameObject.", this);
        }
        else if (providers.Length == 1)
        {
            presentation = providers[0];
        }
    }

    private void OnDestroy()
    {
        presentation = null;
    }

    private void Start()
    {
        if (Errortext != null)
            Errortext.gameObject.SetActive(false);
    }

    public void Display(bool canCancel)
    {
        CanCancel = canCancel;

        if (ChooseSave.Instance != null)
            ChooseSave.Instance.ShowPanel();

        gameObject.SetActive(true);

        if (Errortext != null)
            Errortext.gameObject.SetActive(false);
    }

    public void Confirm()
    {
        if (GameManager.Instance == null ||
            ChooseSave.Instance == null ||
            inputField == null)
        {
            return;
        }

        string playerName =
            inputField.text.Trim();

        if (string.IsNullOrEmpty(playerName))
            return;

        if (ChooseSave.Instance.CheckNameRepeat(
            playerName))
        {
            if (ErrortextCoroutine != null)
                StopCoroutine(ErrortextCoroutine);

            ErrortextCoroutine =
                StartCoroutine(RepeatLog());

            return;
        }

        if (string.IsNullOrEmpty(
            GameManager.Instance.SavePath))
        {
            return;
        }

        string path = null;
        try
        {
            Directory.CreateDirectory(
                GameManager.Instance.SavePath
            );

            string safeName = playerName;
            foreach (char invalidChar in Path.GetInvalidFileNameChars())
            {
                safeName = safeName.Replace(
                    invalidChar.ToString(),
                    "_"
                );
            }

            safeName = safeName.Trim().TrimEnd('.');
            if (string.IsNullOrWhiteSpace(safeName) ||
                safeName == "." ||
                safeName == "..")
            {
                safeName = "Player";
            }

            // Keep directory names portable to Windows, even when a profile
            // was first created on another platform.
            string reservedName = safeName.Split('.')[0].ToUpperInvariant();
            if (reservedName == "CON" || reservedName == "PRN" ||
                reservedName == "AUX" || reservedName == "NUL" ||
                reservedName == "COM1" || reservedName == "COM2" ||
                reservedName == "COM3" || reservedName == "COM4" ||
                reservedName == "COM5" || reservedName == "COM6" ||
                reservedName == "COM7" || reservedName == "COM8" ||
                reservedName == "COM9" || reservedName == "LPT1" ||
                reservedName == "LPT2" || reservedName == "LPT3" ||
                reservedName == "LPT4" || reservedName == "LPT5" ||
                reservedName == "LPT6" || reservedName == "LPT7" ||
                reservedName == "LPT8" || reservedName == "LPT9")
            {
                safeName = "_" + safeName;
            }

            if (safeName.Length > 80)
                safeName = safeName.Substring(0, 80).TrimEnd('.', ' ');
            if (string.IsNullOrWhiteSpace(safeName))
                safeName = "Player";

            path = Path.Combine(
                GameManager.Instance.SavePath,
                safeName
            );

            int suffix = 1;
            while (Directory.Exists(path) || File.Exists(path))
            {
                path = Path.Combine(
                    GameManager.Instance.SavePath,
                    safeName + "_" + suffix
                );
                suffix++;
            }

            Directory.CreateDirectory(path);
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[AddUser] Could not create the profile directory: " +
                exception.Message
            );
            return;
        }

        UserSave userSave = new UserSave
        {
            playerName = playerName
        };

        if (!GameManager.Instance.SaveUserProfile(userSave, path))
        {
            try
            {
                if (Directory.Exists(path) &&
                    Directory.GetFileSystemEntries(path).Length == 0)
                {
                    Directory.Delete(path);
                }
            }
            catch (System.Exception cleanupException)
            {
                Debug.LogWarning(
                    "[AddUser] Could not remove the empty failed profile directory: " +
                    cleanupException.Message
                );
            }

            Debug.LogError("[AddUser] Could not save the new profile.");
            return;
        }

        inputField.text = "";

        CanCancel = true;

        ChooseSave.Instance.LoadSave(
            userSave,
            path
        );

        gameObject.SetActive(false);
    }

    public void Cancel()
    {
        if (CanCancel)
        {
            if (ErrortextCoroutine != null)
                StopCoroutine(ErrortextCoroutine);

            if (Errortext != null)
                Errortext.gameObject.SetActive(false);

            if (inputField != null)
                inputField.text = "";

            gameObject.SetActive(false);

            if (ChooseSave.Instance != null)
                ChooseSave.Instance.ShowPanel();
        }
        else
        {
            if (AudioManager.Instance != null &&
                GameManager.Instance != null &&
                GameManager.Instance.AudioConf != null)
            {
                AudioManager.Instance.PlayEFAudio(
                    GameManager.Instance.AudioConf.Buzzer,
                    transform.position,
                    isAll: true
                );
            }
        }
    }

    private IEnumerator RepeatLog()
    {
        if (AudioManager.Instance != null &&
            GameManager.Instance != null &&
            GameManager.Instance.AudioConf != null)
        {
            AudioManager.Instance.PlayEFAudio(
                GameManager.Instance.AudioConf.Buzzer,
                transform.position,
                isAll: true
            );
        }

        if (Errortext != null)
            Errortext.gameObject.SetActive(true);

        yield return new WaitForSeconds(3f);

        if (Errortext != null)
            Errortext.gameObject.SetActive(false);
    }
}
