/// <summary>
/// View operations and prefab ownership for the profile-selection controller.
/// </summary>
public interface IChooseSavePresentation
{
    bool CanLoadSaveOptions { get; }
    void HideAll();
    void ShowPanel();
    void HideAddUser();
    void HideEditUser();
    void ShowAddUser(bool canCancel);
    void ShowFirstAddUser();
    void ShowEditUser(bool setPlayerName, string playerName);
    SaveOption CreateSaveOption();
    void AttachSaveOption(SaveOption option);
    void DestroySaveOption(SaveOption option);
    void SetContentHeight(float height);
}
