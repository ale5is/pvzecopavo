using UnityEngine.UI;

/// <summary>
/// Narrow input-field binding used by the multiplayer chat command controller.
/// </summary>
public interface IChatInputPresentation
{
    InputField InputField { get; }
}
