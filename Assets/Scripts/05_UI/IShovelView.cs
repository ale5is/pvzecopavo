using UnityEngine;

public interface IShovelView
{
    void SetToolVisible(bool visible);
    void SetCursorPosition(Vector3 position);
    void SetCursorRotation(Quaternion rotation);
    void SetCursorScale(Vector2 scale);
    void ResetCursorPose();
}
