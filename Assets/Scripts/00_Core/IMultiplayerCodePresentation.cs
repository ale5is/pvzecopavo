/// <summary>
/// Relay join-code presentation operations exposed to multiplayer session logic.
/// </summary>
public interface IMultiplayerCodePresentation
{
    bool Show(string joinCode);
    void Hide();
}
