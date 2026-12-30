using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Reemplaza OnMouseEnter/Exit/Over/Down/Up del Input Manager antiguo para objetos de escena
/// (Collider / Collider2D). Funciona con mouse y con pantalla tactil (primer dedo).
/// </summary>
public sealed class SceneInputCompat : MonoBehaviour
{
    // ProjectSettings uses Active Input Handling = Both. Unity already dispatches
    // native OnMouse messages through the legacy mouse path (including its
    // mobile mouse simulation); a second raycast + SendMessage pass duplicates
    // callbacks. Keep this shim dormant unless the project migrates away from
    // the legacy OnMouse route and explicitly revalidates its replacement.
    private static readonly bool UseManualDispatch = false;

    private static SceneInputCompat instance;
    private GameObject hoveredObject;
    private GameObject pressedObject;
    private Camera cachedCamera;

    private void Awake()
    {
        if (!UseManualDispatch)
        {
            enabled = false;
            return;
        }

        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (instance == this)
            instance = null;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        cachedCamera = null;
        hoveredObject = null;
        pressedObject = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        if (!UseManualDispatch)
            return;

        if (instance != null)
            return;

        GameObject go = new GameObject("Scene Input Compat");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SceneInputCompat>();
    }

    private void Update()
    {
        // Antes se salia si no habia Mouse: en celular (solo Touchscreen) nunca se enviaba nada.
        bool isTouch = InputCompat.IsTouchPointer;
        bool down = InputCompat.GetMouseButtonDown(0);
        bool up = InputCompat.GetMouseButtonUp(0);
        bool held = InputCompat.GetMouseButton(0);

        if (Mouse.current == null && Touchscreen.current == null)
        {
            ClearHover();
            ReleasePressedObject();
            return;
        }

        Camera camera = GetCamera();
        if (camera == null)
        {
            ClearHover();
            if (up || (isTouch && !down && !held))
                ReleasePressedObject();
            return;
        }

        // Con el dedo no existe "hover": sin contacto no hay objeto bajo el puntero.
        if (isTouch && !down && !held && !up)
        {
            ClearHover();
            ReleasePressedObject();
            return;
        }

        GameObject current = RaycastObject(camera, InputCompat.mousePosition);
        UpdateHover(current);

        if (current != null && down)
        {
            pressedObject = current;
            current.SendMessage("OnMouseDown", SendMessageOptions.DontRequireReceiver);
        }

        if (current != null)
            current.SendMessage("OnMouseOver", SendMessageOptions.DontRequireReceiver);

        if (up)
        {
            if (pressedObject != null)
            {
                ReleasePressedObject();
            }

            // Al levantar el dedo el puntero desaparece: se cierra el hover (OnMouseExit).
            if (isTouch)
                ClearHover();
        }
    }

    private Camera GetCamera()
    {
        if (cachedCamera != null && cachedCamera.isActiveAndEnabled)
            return cachedCamera;

        // Handle scene changes through sceneLoaded instead of searching for
        // Camera.main on every frame.
        cachedCamera = Camera.main;
        return cachedCamera;
    }

    private GameObject RaycastObject(Camera camera, Vector3 screenPosition)
    {
        Ray ray = camera.ScreenPointToRay(screenPosition);

        bool found3D = Physics.Raycast(
            ray,
            out RaycastHit hit3D,
            Mathf.Infinity,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.UseGlobal);

        RaycastHit2D hit2D = Physics2D.GetRayIntersection(
            ray,
            Mathf.Infinity,
            Physics2D.DefaultRaycastLayers);

        bool found2D = hit2D.collider != null;

        if (found3D && found2D)
        {
            if (hit3D.distance <= hit2D.distance)
                return hit3D.collider.gameObject;

            return hit2D.collider.gameObject;
        }

        if (found3D)
            return hit3D.collider.gameObject;

        if (found2D)
            return hit2D.collider.gameObject;

        return null;
    }

    private void UpdateHover(GameObject current)
    {
        if (current == hoveredObject)
            return;

        if (hoveredObject != null)
            hoveredObject.SendMessage("OnMouseExit", SendMessageOptions.DontRequireReceiver);

        hoveredObject = current;

        if (hoveredObject != null)
            hoveredObject.SendMessage("OnMouseEnter", SendMessageOptions.DontRequireReceiver);
    }

    private void ReleasePressedObject()
    {
        if (pressedObject == null)
            return;

        GameObject target = pressedObject;
        pressedObject = null;
        target.SendMessage("OnMouseUp", SendMessageOptions.DontRequireReceiver);
    }

    private void ClearHover()
    {
        if (hoveredObject == null)
            return;

        hoveredObject.SendMessage("OnMouseExit", SendMessageOptions.DontRequireReceiver);
        hoveredObject = null;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
            return;

        ReleasePressedObject();
        ClearHover();
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused)
            return;

        ReleasePressedObject();
        ClearHover();
    }
}
