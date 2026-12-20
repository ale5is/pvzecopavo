using System;
using UnityEngine;

public class StartSceneManager : MonoBehaviour
{
    public static StartSceneManager Instance;

    public ChangeUser changeUser;

    [NonSerialized] private IStartSceneManagerView view;

    private void Awake()
    {
        Instance = this;
        ResolveView();
    }

    private void ResolveView()
    {
        view = null;
        MonoBehaviour[] components = GetComponents<MonoBehaviour>();
        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] is IStartSceneManagerView startSceneView)
            {
                view = startSceneView;
                return;
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        // La inicializacin del jugador ahora la controla GameManager.
    }

    public void LoadStartScence(bool PlayAnim)
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.LocalPlayerSave == null)
        {
            return;
        }

        if (view != null)
        {
            SetVisible(view.StoreTransform, GameManager.Instance.LocalPlayerSave.StoreLvl > 0);
            SetVisible(view.AlmanacTransform, GameManager.Instance.LocalPlayerSave.AlmanacUnLock);
        }

        if (!PlayAnim)
            return;

        if (view != null)
        {
            if (view.BackLeft != null)
                view.BackLeft.Play("", 0, 0f);

            if (view.BackCenter != null)
                view.BackCenter.Play("", 0, 0f);

            if (view.BackRight != null)
                view.BackRight.Play("", 0, 0f);
        }

        if (changeUser != null)
            changeUser.PlayAnimation();
    }

    public void SetAdventureLevelText(string value)
    {
        if (view != null && view.AdventureText != null)
            view.AdventureText.text = value;
    }

    private static void SetVisible(Transform target, bool visible)
    {
        if (target != null)
            target.localScale = visible ? new Vector3(0.6f, 0.6f, 0.6f) : Vector3.zero;
    }

    public void GoEndLess()
    {
        if (AudioManager.Instance != null &&
            GameManager.Instance != null &&
            GameManager.Instance.AudioConf != null)
        {
            AudioManager.Instance.PlayEFAudio(
                GameManager.Instance.AudioConf.ButtonClick,
                transform.position,
                isAll: true
            );
        }

        Invoke(nameof(DoGoEndLess), 0.5f);
    }

    private void DoGoEndLess()
    {
        Debug.Log("Go Endless");
    }
}
