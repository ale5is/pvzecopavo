using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Narrow view bindings used by the profile-edit controller.
/// </summary>
public interface IEditUserPresentation
{
    InputField InputField { get; }
    GameObject ConfirmDelete { get; }
}
