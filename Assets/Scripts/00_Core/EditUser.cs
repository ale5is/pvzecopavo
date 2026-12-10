using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class EditUser : MonoBehaviour
{
	public GameObject ConfirmDelete;

	public InputField inputField;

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

	public void EditCancel()
	{
		if (ChooseSave.Instance != null)
		{
			ChooseSave.Instance.transform.localScale = Vector3.one;
			ChooseSave.Instance.gameObject.SetActive(true);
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
			UIManager.Instance.ConfirmPanel == null)
		{
			Debug.LogWarning("[EditUser] Delete confirmation is unavailable.");
			return;
		}

		// Bind the confirmation to the profile shown when the dialog opened.
		// The current selection may change before the user confirms.
		SaveOption target = ChooseSave.Instance.SelectedSaveOption;
		string targetName = target.userSave.playerName;

		UIManager.Instance.ConfirmPanel.InitEvent(() =>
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
		if (ChooseSave.Instance == null)
			return;

		DeleteConfirm(ChooseSave.Instance.SelectedSaveOption);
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
				UIManager.Instance.ConfirmPanel != null)
			{
				UIManager.Instance.ConfirmPanel.InitEvent(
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
				UIManager.Instance.ConfirmPanel != null)
			{
				UIManager.Instance.ConfirmPanel.InitEvent(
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
