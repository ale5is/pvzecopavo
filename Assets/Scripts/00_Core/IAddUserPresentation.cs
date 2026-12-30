using UnityEngine.UI;

/// <summary>
/// Narrow view bindings used by the profile-creation controller.
/// </summary>
public interface IAddUserPresentation
{
    InputField InputField { get; }
    Text ErrorText { get; }
}
