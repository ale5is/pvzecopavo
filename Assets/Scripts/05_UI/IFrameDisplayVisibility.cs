/// <summary>
/// Controls visibility of the scene-owned FPS display independently of the
/// settings panel's inactive view hierarchy.
/// </summary>
public interface IFrameDisplayVisibility
{
    void SetVisible(bool visible);
}
