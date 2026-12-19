using UnityEngine;
using UnityEngine.EventSystems;

public class SeedCChangePage : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler, IPointerClickHandler
{
    [System.NonSerialized] private ISeedCChangePageView view;

    private ISeedCChangePageView View
    {
        get
        {
            if (view != null)
                return view;

            ISeedCChangePageView resolved = null;
            MonoBehaviour[] components = GetComponents<MonoBehaviour>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] is ISeedCChangePageView candidate)
                {
                    if (resolved != null)
                        throw new MissingComponentException("SeedCChangePage has more than one ISeedCChangePageView provider.");
                    resolved = candidate;
                }
            }

            if (resolved == null)
                throw new MissingComponentException("SeedCChangePage requires one same-object ISeedCChangePageView provider.");

            view = resolved;
            return view;
        }
    }

	public int BtnType;

	private void Awake()
	{
        View.SetLightVisible(false);
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
        View.SetLightVisible(true);
	}

	public void OnPointerExit(PointerEventData eventData)
	{
        View.SetLightVisible(false);
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.ButtonClick, base.transform.position, isAll: true);
		if (BtnType == 1)
		{
			SeedChooser.Instance.CurrPage++;
		}
		else if (BtnType == 2)
		{
			SeedChooser.Instance.CurrPage--;
		}
		else if (BtnType == 4 && GameManager.Instance != null)
		{
			if (!GameManager.Instance.TryLoadLastCard())
				Debug.LogWarning("SeedCChangePage: SeedBank persistence context is unavailable; saved cards were not restored.");
		}
	}
}
