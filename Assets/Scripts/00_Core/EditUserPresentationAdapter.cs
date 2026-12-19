using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Owns the existing profile-name input and delete-confirmation panel references.
/// </summary>
public sealed class EditUserPresentationAdapter : MonoBehaviour, IEditUserPresentation
{
    [SerializeField] private InputField inputField;
    [SerializeField] private GameObject confirmDelete;

    InputField IEditUserPresentation.InputField => inputField;
    GameObject IEditUserPresentation.ConfirmDelete => confirmDelete;
}
