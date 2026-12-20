using UnityEngine;

[DisallowMultipleComponent]
public sealed class ShovelViewAdapter : MonoBehaviour, IShovelView
{
    private Transform cursor;
    private bool cursorResolved;

    private Transform Cursor
    {
        get
        {
            if (!cursorResolved)
            {
                cursorResolved = true;
                cursor = transform.Find("shovel");
                if (cursor == null)
                    Debug.LogError("[ShovelViewAdapter] Expected the original child named 'shovel'.", this);
            }

            return cursor;
        }
    }

    public void SetToolVisible(bool visible)
    {
        transform.localScale = visible ? Vector3.one : Vector3.zero;
    }

    public void SetCursorPosition(Vector3 position)
    {
        if (Cursor != null)
            Cursor.position = position;
    }

    public void SetCursorRotation(Quaternion rotation)
    {
        if (Cursor != null)
            Cursor.localRotation = rotation;
    }

    public void SetCursorScale(Vector2 scale)
    {
        if (Cursor != null)
            Cursor.localScale = scale;
    }

    public void ResetCursorPose()
    {
        if (Cursor == null)
            return;

        Cursor.localRotation = Quaternion.identity;
        Cursor.localPosition = Vector3.zero;
    }
}
