using System.Collections.Generic;
using System.IO;
using System.Linq;
using SaveClass;
using UnityEngine;

public class ChooseSave : MonoBehaviour, IProfileSelectionPresentation
{
    public static ChooseSave Instance;

    public SaveOption SelectedSaveOption;

    private IChooseSavePresentation presentation;

    private readonly List<SaveOption> saveOptions =
        new List<SaveOption>();

    private void Awake()
    {
        Instance = this;

        IChooseSavePresentation[] providers = GetComponents<MonoBehaviour>()
            .OfType<IChooseSavePresentation>().ToArray();
        if (providers.Length > 1)
            Debug.LogError("[ChooseSave] Expected exactly one ChooseSave presentation provider on this GameObject.", this);
        else if (providers.Length == 1)
            presentation = providers[0];

        ProfileSelectionPresentationRegistry.Register(this);

        if (GameManager.Instance != null)
            GameManager.Instance.BindProfileSelectionPresentation(this);
    }

    private void OnDestroy()
    {
        presentation = null;
        ProfileSelectionPresentationRegistry.Unregister(this);

        if (GameManager.Instance != null)
            GameManager.Instance.UnbindProfileSelectionPresentation(this);

        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        HideUI();
    }

    private void HideUI()
    {
        if (presentation != null)
            presentation.HideAll();
    }

    public void ShowPanel()
    {
        if (presentation != null)
            presentation.ShowPanel();
    }

    public bool CheckNameRepeat(string Name)
    {
        for (int i = 0; i < saveOptions.Count; i++)
        {
            SaveOption option = saveOptions[i];

            if (option != null &&
                option.SaveNameText != null &&
                option.SaveNameText.text == Name)
            {
                return true;
            }
        }

        return false;
    }

    public void ShowEditUser()
    {
        if (SelectedSaveOption == null || presentation == null)
        {
            return;
        }
        bool hasPlayerName = SelectedSaveOption.userSave != null;
        presentation.ShowEditUser(
            hasPlayerName,
            hasPlayerName ? SelectedSaveOption.userSave.playerName : null);
    }

    public void ShowAddUser()
    {
        if (presentation == null)
            return;
        presentation.ShowAddUser(true);
    }

    public void ShowFirstAddUser()
    {
        ClearOptions();

        if (presentation != null)
            presentation.ShowFirstAddUser();
    }

    public void LoadSave(UserSave saveUser, string path)
    {
        if (GameManager.Instance == null ||
            saveUser == null ||
            string.IsNullOrEmpty(path))
        {
            return;
        }

        GameManager.Instance.LoadSave(
            saveUser,
            path
        );

        Cancel();
    }

    public void Confirm()
    {
        if (SelectedSaveOption == null ||
            SelectedSaveOption.userSave == null ||
            SelectedSaveOption.Path == null)
        {
            return;
        }

        LoadSave(
            SelectedSaveOption.userSave,
            SelectedSaveOption.Path.FullName
        );
    }

    public void Cancel()
    {
        ClearOptions();
        HideUI();
    }

    private void ClearOptions()
    {
        for (int i = 0; i < saveOptions.Count; i++)
        {
            if (saveOptions[i] != null)
            {
                if (presentation != null)
                    presentation.DestroySaveOption(saveOptions[i]);
                else
                    Destroy(saveOptions[i].gameObject);
            }
        }

        saveOptions.Clear();
        SelectedSaveOption = null;

        if (presentation != null)
            presentation.SetContentHeight(20f);
    }

    public void LoadSavegroup()
    {
        if (presentation == null)
            return;
        presentation.ShowPanel();
        presentation.HideAddUser();
        presentation.HideEditUser();

        ClearOptions();

        if (!presentation.CanLoadSaveOptions)
            return;

        if (GameManager.Instance == null)
        {
            ShowFirstAddUser();
            return;
        }

        string savePath =
            GameManager.Instance.SavePath;

        if (string.IsNullOrEmpty(savePath))
        {
            ShowFirstAddUser();
            return;
        }

        try
        {
            if (!Directory.Exists(savePath))
            {
                Directory.CreateDirectory(savePath);
                ShowFirstAddUser();
                return;
            }
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[ChooseSave] Could not access the save directory: " + exception.Message);
            return;
        }

        DirectoryInfo[] directories;
        try
        {
            directories = new DirectoryInfo(savePath).GetDirectories();
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[ChooseSave] Could not enumerate profiles: " + exception.Message);
            return;
        }

        for (int i = 0; i < directories.Length; i++)
        {
            DirectoryInfo directory =
                directories[i];

            if (!GameManager.Instance.TryReadUserProfile(
                directory.FullName,
                out UserSave saveUser))
            {
                continue;
            }

            SaveOption component = null;
            try
            {
                component = presentation.CreateSaveOption();

                if (component == null)
                {
                    Debug.LogError("[ChooseSave] Save option prefab is missing its SaveOption component.");
                    continue;
                }

                component.GetSaveinfo(saveUser, directory);
                presentation.AttachSaveOption(component);
                saveOptions.Add(component);
            }
            catch (System.Exception exception)
            {
                if (component != null)
                    presentation.DestroySaveOption(component);

                Debug.LogWarning(
                    "[ChooseSave] Skipping unreadable profile '" +
                    directory.Name + "': " + exception.Message
                );
                continue;
            }
        }

        presentation.SetContentHeight(45f * saveOptions.Count);

        if (saveOptions.Count == 0)
        {
            ShowFirstAddUser();
            return;
        }

        if (GameManager.Instance.LocalPlayerSave != null)
        {
            for (int i = 0; i < saveOptions.Count; i++)
            {
                SaveOption option =
                    saveOptions[i];

                if (option == null ||
                    option.userSave == null)
                {
                    continue;
                }

                if (option.userSave.playerName ==
                    GameManager.Instance.LocalPlayerSave.playerName)
                {
                    SelectedSaveOption = option;

                    option.OnPointerClick(null);
                    option.transform.SetSiblingIndex(0);

                    return;
                }
            }
        }

        SelectedSaveOption = saveOptions[0];

        SelectedSaveOption.OnPointerClick(null);
        SelectedSaveOption.transform.SetSiblingIndex(0);
    }

    public void RenewSelect(SaveOption saveOption)
    {
        if (saveOption == null)
            return;

        SelectedSaveOption = saveOption;

        for (int i = 0; i < saveOptions.Count; i++)
        {
            if (saveOptions[i] != null)
                saveOptions[i].RenewSelect();
        }
    }
}
