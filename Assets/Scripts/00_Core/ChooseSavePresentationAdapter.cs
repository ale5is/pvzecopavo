using UnityEngine;

/// <summary>
/// Owns the profile-selection form roots, content container and SaveOption prefab.
/// </summary>
public sealed class ChooseSavePresentationAdapter : MonoBehaviour, IChooseSavePresentation
{
    [SerializeField] private GameObject saveOptionPrefab;
    [SerializeField] private GameObject content;
    [SerializeField] private AddUser addUser;
    [SerializeField] private EditUser editUser;
    [SerializeField] private GameObject showCanvas;

    public bool CanLoadSaveOptions => saveOptionPrefab != null && content != null;

    public void HideAll()
    {
        if (showCanvas != null)
            showCanvas.SetActive(false);
        HideAddUser();
        HideEditUser();
    }

    public void ShowPanel()
    {
        if (showCanvas != null)
            showCanvas.SetActive(true);
    }

    public void HideAddUser()
    {
        if (addUser != null)
            addUser.gameObject.SetActive(false);
    }

    public void HideEditUser()
    {
        if (editUser != null)
            editUser.gameObject.SetActive(false);
    }

    public void ShowAddUser(bool canCancel)
    {
        if (addUser == null)
            return;
        ShowPanel();
        HideEditUser();
        addUser.Display(canCancel);
    }

    public void ShowFirstAddUser()
    {
        if (showCanvas != null)
            showCanvas.SetActive(false);
        HideEditUser();
        if (addUser != null)
            addUser.Display(false);
    }

    public void ShowEditUser(bool setPlayerName, string playerName)
    {
        if (editUser == null)
            return;
        ShowPanel();
        HideAddUser();
        if (setPlayerName)
            editUser.SetPlayerName(playerName);
        editUser.gameObject.SetActive(true);
    }

    public SaveOption CreateSaveOption()
    {
        if (saveOptionPrefab == null)
            return null;
        GameObject instance = Instantiate(saveOptionPrefab);
        if (instance == null)
            return null;
        SaveOption option = instance.GetComponent<SaveOption>();
        if (option == null)
            Destroy(instance);
        return option;
    }

    public void AttachSaveOption(SaveOption option)
    {
        if (option == null || content == null)
            return;
        option.transform.SetParent(content.transform, false);
        option.gameObject.SetActive(true);
    }

    public void DestroySaveOption(SaveOption option)
    {
        if (option != null)
            Destroy(option.gameObject);
    }

    public void SetContentHeight(float height)
    {
        if (content == null)
            return;
        RectTransform rect = content.GetComponent<RectTransform>();
        if (rect != null)
            rect.sizeDelta = new Vector2(0f, height);
    }
}
