using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class EditUser : MonoBehaviour
{
	private IEditUserPresentation presentation;
	private GameObject ConfirmDelete => presentation != null ? presentation.ConfirmDelete : null;
	private InputField inputField => presentation != null ? presentation.InputField : null;

	private void Awake()
	{
		IEditUserPresentation[] providers = GetComponents<MonoBehaviour>()
			.OfType<IEditUserPresentation>().ToArray();
		if (providers.Length > 1)
		{
			Debug.LogError("[EditUser] Expected exactly one EditUser presentation provider on this GameObject.", this);
		}
		else if (providers.Length == 1)
		{
			presentation = providers[0];
		}
	}

	private void OnDestroy()
	{
		presentation = null;
	}

	private void Start()
	{
		if (ConfirmDelete != null)
			ConfirmDelete.SetActive(false);
	}

	public void EditConfirm()
	{
		if (ChooseSave.Instance == null ||
			ChooseSave.Instance.SelectedSaveOption == null ||
			ChooseSave.Instance.SelectedSaveOption.userSave == null ||
			ChooseSave.Instance.SelectedSaveOption.Path == null ||
			inputField == null ||
			GameManager.Instance == null)
		{
			return;
		}

		string newName = inputField.text.Trim();
		var selected = ChooseSave.Instance.SelectedSaveOption;

		if (!string.IsNullOrEmpty(newName) &&
			newName != selected.userSave.playerName &&
			!ChooseSave.Instance.CheckNameRepeat(newName))
		{
			string previousName = selected.userSave.playerName;
			selected.userSave.playerName = newName;

			if (GameManager.Instance.SaveUserProfile(
				selected.userSave,
				selected.Path.FullName))
			{
				if (GameManager.Instance.IsCurrentProfileDirectory(
					selected.Path.FullName))
				{
					if (GameManager.Instance.LocalPlayerSave != null)
						GameManager.Instance.LocalPlayerSave.playerName = newName;

					if (StartSceneManager.Instance != null &&
						StartSceneManager.Instance.changeUser != null &&
						StartSceneManager.Instance.changeUser.NameText != null)
					{
						StartSceneManager.Instance.changeUser.NameText.text = newName + "!";
					}

					GameManager.Instance.SaveUserInfo();
				}

				inputField.text = "";
			}
			else
			{
				selected.userSave.playerName = previousName;
				Debug.LogError("[EditUser] Could not save the renamed profile.");
			}
		}

		EditCancel();
	}

	public void SetPlayerName(string playerName)
	{
		if (inputField != null)
			inputField.text = playerName ?? string.Empty;
	}

	public void EditCancel()
	{
		if (ChooseSave.Instance != null)
		{
            ChooseSave.Instance.ShowPanel();
			ChooseSave.Instance.LoadSavegroup();
		}

		base.gameObject.SetActive(false);
	}

	public void OpenDelete()
	{
		if (ChooseSave.Instance == null ||
			ChooseSave.Instance.SelectedSaveOption == null ||
			ChooseSave.Instance.SelectedSaveOption.userSave == null ||
			UIManager.Instance == null ||
			UIManager.Instance.ConfirmPanelPresentation == null)
		{
			Debug.LogWarning("[EditUser] Delete confirmation is unavailable.");
			return;
		}

		// Bind the confirmation to the profile shown when the dialog opened.
		// The current selection may change before the user confirms.
		SaveOption target = ChooseSave.Instance.SelectedSaveOption;
		string targetName = target.userSave.playerName;

		UIManager.Instance.ConfirmPanelPresentation.InitEvent(() =>
		{
			if (AudioManager.Instance != null &&
				GameManager.Instance != null &&
				GameManager.Instance.AudioConf != null)
			{
				AudioManager.Instance.PlayEFAudio(
					GameManager.Instance.AudioConf.ButtonClick,
					base.transform.position,
					isAll: true
				);
			}

			DeleteConfirm(target);
		}, "Seguro de eliminar？", targetName, "No se puede revertir.");
	}

	public void DeleteConfirm()
	{
		// Preserve old UnityEvent bindings without allowing an unconfirmed delete.
		OpenDelete();
	}

	private void DeleteConfirm(SaveOption selected)
	{
		// Do not delete anything if the captured row or its path became invalid,
		// or if the profile manager is unavailable to verify active-profile safety.
		if (ChooseSave.Instance == null ||
			selected == null ||
			selected.userSave == null ||
			selected.Path == null ||
			GameManager.Instance == null)
		{
			return;
		}

		if (selected.Path != null &&
			GameManager.Instance.IsCurrentProfileDirectory(selected.Path.FullName))
		{
			if (UIManager.Instance != null &&
				UIManager.Instance.ConfirmPanelPresentation != null)
			{
				UIManager.Instance.ConfirmPanelPresentation.InitEvent(
					() => { },
					"No se puede eliminar el perfil activo",
					"Cambia primero a otro perfil y vuelve a intentar eliminar este.",
					""
				);
			}
			else
			{
				Debug.LogWarning("[EditUser] The active profile cannot be deleted while it is loaded.");
			}
			return;
		}

		if (!selected.DeleteSave())
		{
			if (UIManager.Instance != null &&
				UIManager.Instance.ConfirmPanelPresentation != null)
			{
				UIManager.Instance.ConfirmPanelPresentation.InitEvent(
					() => { },
					"No se pudo eliminar el perfil",
					"Comprueba los permisos de la carpeta e inténtalo de nuevo.",
					""
				);
			}
			return;
		}

		ChooseSave.Instance.SelectedSaveOption = null;
		EditCancel();

		if (ConfirmDelete != null)
			ConfirmDelete.SetActive(false);
	}

	public void DeleteCancel()
	{
		base.gameObject.SetActive(true);
		if (ConfirmDelete != null)
			ConfirmDelete.SetActive(false);
	}
}
