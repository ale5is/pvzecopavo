/// <summary>Pure scroll and touch-drag policy used by the camera presentation component.</summary>
public static class CameraScrollPolicy
{
    public static float ResolveScrollDelta(
        float wheelDelta,
        bool isMobilePlatform,
        int touchCount,
        bool touchBegan,
        bool touchMoved,
        bool touchEndedOrCanceled,
        float touchY,
        ref bool isDragging,
        ref float lastTouchY)
    {
        float delta = wheelDelta;
        if (isMobilePlatform && touchCount == 1)
        {
            if (touchBegan)
            {
                isDragging = true;
                lastTouchY = touchY;
            }
            else if (touchMoved)
            {
                if (isDragging)
                {
                    delta = -(touchY - lastTouchY) * 0.002f;
                    lastTouchY = touchY;
                }
            }
            else if (touchEndedOrCanceled)
            {
                isDragging = false;
            }
        }

        return delta;
    }

    public static float ApplyScroll(
        float currentTarget,
        float delta,
        float scrollSpeed,
        float minimum,
        float maximum)
    {
        float target = currentTarget + delta * scrollSpeed;
        if (target < minimum)
            return minimum;
        if (target > maximum)
            return maximum;
        return target;
    }
}
