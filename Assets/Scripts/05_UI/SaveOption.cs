using System.IO;
using SaveClass;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SaveOption : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler, IPointerClickHandler
{
    public Text SaveNameText;

    public Image BackGround;

    public UserSave userSave;

    public DirectoryInfo Path;

    public void GetSaveinfo(
        UserSave saveUser,
        DirectoryInfo path)
    {
        Path = path;
        userSave = saveUser;

        if (SaveNameText != null &&
            saveUser != null)
        {
            SaveNameText.text =
                saveUser.playerName;
        }
    }

    public void RenewSelect()
    {
        if (BackGround != null)
        {
            BackGround.color =
                new Color32(
                    30,
                    30,
                    44,
                    byte.MaxValue
                );
        }
    }

    public bool DeleteSave()
    {
        if (Path == null ||
            !Path.Exists)
        {
            return false;
        }

        if (GameManager.Instance == null ||
            !GameManager.Instance.IsManagedProfileDirectory(Path.FullName))
        {
            Debug.LogWarning(
                "[SaveOption] Refusing to delete a profile outside the managed save directory."
            );
            return false;
        }

        if (GameManager.Instance.IsCurrentProfileDirectory(Path.FullName))
        {
            Debug.LogWarning(
                "[SaveOption] Refusing to delete the currently active profile."
            );
            return false;
        }

        try
        {
            Path.Delete(
                recursive: true
            );

            return !Path.Exists;
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[SaveOption] Could not delete profile '" +
                Path.FullName + "': " + exception.Message
            );
            return false;
        }
    }

    public void OnPointerClick(
        PointerEventData eventData)
    {
        if (ChooseSave.Instance == null)
            return;

        ChooseSave.Instance.RenewSelect(this);

        if (BackGround != null)
        {
            BackGround.color =
                new Color32(
                    20,
                    180,
                    15,
                    byte.MaxValue
                );
        }
    }

    public void OnPointerEnter(
        PointerEventData eventData)
    {
        if (SaveNameText != null)
        {
            SaveNameText.color =
                new Color32(
                    byte.MaxValue,
                    byte.MaxValue,
                    byte.MaxValue,
                    byte.MaxValue
                );
        }
    }

    public void OnPointerExit(
        PointerEventData eventData)
    {
        if (SaveNameText != null)
        {
            SaveNameText.color =
                new Color32(
                    250,
                    220,
                    80,
                    byte.MaxValue
                );
        }
    }
}