using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Owns the existing input and duplicate-name error label on the AddUser view.
/// It has no lifecycle initialization; AddUser resolves it on the same object.
/// </summary>
public sealed class AddUserPresentationAdapter : MonoBehaviour, IAddUserPresentation
{
    [SerializeField] private InputField inputField;
    [SerializeField] private Text errorText;

    InputField IAddUserPresentation.InputField => inputField;
    Text IAddUserPresentation.ErrorText => errorText;
}
