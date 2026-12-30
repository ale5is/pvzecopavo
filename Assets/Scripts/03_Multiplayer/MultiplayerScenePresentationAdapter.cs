using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class MultiplayerScenePresentationAdapter : MonoBehaviour, IMultiplayerScenePresentation
{
    private readonly List<Animator> shovelAnims = new List<Animator>(4);
    private readonly List<Animator> hammerAnims = new List<Animator>(4);
    private Animator gridSelector;
    private TextMesh gridSelectorName;

    public List<Animator> ShovelAnims
    {
        get
        {
            if (shovelAnims.Count != 4)
                TryResolvePresentation();
            return shovelAnims;
        }
    }

    public List<Animator> HammerAnims
    {
        get
        {
            if (hammerAnims.Count != 4)
                TryResolvePresentation();
            return hammerAnims;
        }
    }

    public Animator GridSelector
    {
        get
        {
            if (gridSelector == null)
                TryResolvePresentation();
            return gridSelector;
        }
    }

    public TextMesh GridSelectorName
    {
        get
        {
            if (gridSelectorName == null)
                TryResolvePresentation();
            return gridSelectorName;
        }
    }

    private void Awake()
    {
        if (TryResolvePresentation())
            MultiplayerScenePresentationRegistry.Register(this);
    }

    private void OnDestroy()
    {
        MultiplayerScenePresentationRegistry.Unregister(this);
    }

    private bool TryResolvePresentation()
    {
        string[] shovelPaths =
        {
            "SomeItem/ShovelAnim",
            "SomeItem/ShovelAnim (1)",
            "SomeItem/ShovelAnim (2)",
            "SomeItem/ShovelAnim (3)"
        };
        string[] hammerPaths =
        {
            "SomeItem/Hammer",
            "SomeItem/Hammer (1)",
            "SomeItem/Hammer (2)",
            "SomeItem/Hammer (3)"
        };

        shovelAnims.Clear();
        hammerAnims.Clear();
        for (int i = 0; i < shovelPaths.Length; i++)
        {
            Animator animator = FindAnimator(shovelPaths[i]);
            if (animator == null)
                return LogResolutionFailure(shovelPaths[i]);
            shovelAnims.Add(animator);
        }

        for (int i = 0; i < hammerPaths.Length; i++)
        {
            Animator animator = FindAnimator(hammerPaths[i]);
            if (animator == null)
                return LogResolutionFailure(hammerPaths[i]);
            hammerAnims.Add(animator);
        }

        gridSelector = FindAnimator("SomeItem/Gridselector1");
        gridSelectorName = FindTextMesh("SomeItem/Gridselector1/board_selector_arrows_3/PlayerName");
        if (gridSelector == null)
            return LogResolutionFailure("SomeItem/Gridselector1");
        if (gridSelectorName == null)
            return LogResolutionFailure("SomeItem/Gridselector1/board_selector_arrows_3/PlayerName");

        return true;
    }

    private Animator FindAnimator(string relativePath)
    {
        Transform target = transform.Find(relativePath);
        return target != null ? target.GetComponent<Animator>() : null;
    }

    private TextMesh FindTextMesh(string relativePath)
    {
        Transform target = transform.Find(relativePath);
        return target != null ? target.GetComponent<TextMesh>() : null;
    }

    private bool LogResolutionFailure(string path)
    {
        shovelAnims.Clear();
        hammerAnims.Clear();
        gridSelector = null;
        gridSelectorName = null;
        Debug.LogError("[MultiplayerScenePresentationAdapter] Could not resolve presentation object: " + path, this);
        return false;
    }
}
