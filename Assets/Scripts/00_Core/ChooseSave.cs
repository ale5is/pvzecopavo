using System.Collections.Generic;
using System.IO;
using SaveClass;
using UnityEngine;

public class ChooseSave : MonoBehaviour, IProfileSelectionPresentation
{
    public static ChooseSave Instance;

    public GameObject SaveOption;
    public GameObject Content;
    public AddUser AddUser;
    public EditUser EditUser;
    public SaveOption SelectedSaveOption;
    public GameObject ShowCanvas;

    private readonly List<SaveOption> saveOptions =
        new List<SaveOption>();

    private void Awake()
    {
        Instance = this;
        ProfileSelectionPresentationRegistry.Register(this);

        if (GameManager.Instance != null)
            GameManager.Instance.BindProfileSelectionPresentation(this);
    }

    private void OnDestroy()
    {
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
        if (ShowCanvas != null)
            ShowCanvas.SetActive(false);

        if (AddUser != null)
            AddUser.gameObject.SetActive(false);

        if (EditUser != null)
            EditUser.gameObject.SetActive(false);
    }

    public void ShowPanel()
    {
        if (ShowCanvas != null)
            ShowCanvas.SetActive(true);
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
        if (SelectedSaveOption == null ||
            EditUser == null)
        {
            return;
        }

        ShowPanel();

        if (AddUser != null)
            AddUser.gameObject.SetActive(false);

        EditUser.gameObject.SetActive(true);

        if (EditUser.inputField != null &&
            SelectedSaveOption.userSave != null)
        {
            EditUser.inputField.text =
                SelectedSaveOption.userSave.playerName;
        }
    }

    public void ShowAddUser()
    {
        if (AddUser == null)
            return;

        ShowPanel();

        if (EditUser != null)
            EditUser.gameObject.SetActive(false);

        AddUser.Display(true);
    }

    public void ShowFirstAddUser()
    {
        ClearOptions();

        ShowPanel();

        if (EditUser != null)
            EditUser.gameObject.SetActive(false);

        if (AddUser != null)
            AddUser.Display(false);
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
                Destroy(saveOptions[i].gameObject);
        }

        saveOptions.Clear();
        SelectedSaveOption = null;

        if (Content != null)
        {
            RectTransform rect =
                Content.GetComponent<RectTransform>();

            if (rect != null)
                rect.sizeDelta =
                    new Vector2(0f, 20f);
        }
    }

    public void LoadSavegroup()
    {
        ShowPanel();

        if (AddUser != null)
            AddUser.gameObject.SetActive(false);

        if (EditUser != null)
            EditUser.gameObject.SetActive(false);

        ClearOptions();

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

        if (SaveOption == null ||
            Content == null)
        {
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

            GameObject optionObject = null;
            try
            {
                optionObject = Instantiate(SaveOption);
                SaveOption component = optionObject != null
                    ? optionObject.GetComponent<SaveOption>()
                    : null;

                if (component == null)
                {
                    if (optionObject != null)
                        Destroy(optionObject);

                    Debug.LogError("[ChooseSave] Save option prefab is missing its SaveOption component.");
                    continue;
                }

                component.GetSaveinfo(saveUser, directory);
                component.transform.SetParent(Content.transform, false);
                component.gameObject.SetActive(true);
                saveOptions.Add(component);
            }
            catch (System.Exception exception)
            {
                if (optionObject != null)
                    Destroy(optionObject);

                Debug.LogWarning(
                    "[ChooseSave] Skipping unreadable profile '" +
                    directory.Name + "': " + exception.Message
                );
                continue;
            }
        }

        if (Content != null)
        {
            RectTransform rect =
                Content.GetComponent<RectTransform>();

            if (rect != null)
            {
                rect.sizeDelta =
                    new Vector2(
                        0f,
                        45f * saveOptions.Count
                    );
            }
        }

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
