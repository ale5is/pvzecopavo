/// <summary>
/// Focus-overlay operations exposed to scene controllers without owning UI objects.
/// </summary>
public interface IUIFocusOverlay
{
    void Open(bool isBlack);
    void Close();
}
