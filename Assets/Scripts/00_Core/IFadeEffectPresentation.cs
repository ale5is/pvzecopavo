using UnityEngine.Events;

/// <summary>Presentation capability for the existing full-screen fade overlay.</summary>
public interface IFadeEffectPresentation
{
    void FadeOut();
    void FadeIn();
    void FadeOutIn(UnityAction action);
}
