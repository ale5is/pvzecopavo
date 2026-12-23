using UnityEngine;

[DisallowMultipleComponent]
public sealed class ChooserPresentationAdapter : MonoBehaviour, IChooserPresentation
{
    [SerializeField] private SeedChooser seedChooser;
    [SerializeField] private ZombieChooser zombieChooser;

    public void SetChooserType(SeedBankType type)
    {
        if (seedChooser == null || zombieChooser == null)
            return;

        if (type == SeedBankType.SunBank)
        {
            seedChooser.gameObject.SetActive(true);
            zombieChooser.gameObject.SetActive(false);

            if (seedChooser.ChangeChooserBtn != null)
                seedChooser.ChangeChooserBtn.gameObject.SetActive(false);
            if (zombieChooser.ChangeChooserBtn != null)
                zombieChooser.ChangeChooserBtn.gameObject.SetActive(false);
        }
        else if (type == SeedBankType.MoonBank)
        {
            seedChooser.gameObject.SetActive(false);
            zombieChooser.gameObject.SetActive(true);

            seedChooser.ChangeChooserBtn.gameObject.SetActive(false);
            zombieChooser.ChangeChooserBtn.gameObject.SetActive(false);
        }
        else if (type == SeedBankType.SunAndMoonBank)
        {
            seedChooser.gameObject.SetActive(true);
            zombieChooser.gameObject.SetActive(false);

            if (seedChooser.ChangeChooserBtn != null)
                seedChooser.ChangeChooserBtn.gameObject.SetActive(true);
            if (zombieChooser.ChangeChooserBtn != null)
                zombieChooser.ChangeChooserBtn.gameObject.SetActive(true);
        }
    }

    public void ChangeChooser()
    {
        if (seedChooser == null || zombieChooser == null)
            return;

        bool seed = !seedChooser.gameObject.activeSelf;
        seedChooser.gameObject.SetActive(seed);
        zombieChooser.gameObject.SetActive(!seed);
    }

    public int GetPlantPageCount()
    {
        return seedChooser != null && seedChooser.Pages != null ? seedChooser.Pages.Count : 0;
    }

    public int GetZombiePageCount()
    {
        return zombieChooser != null && zombieChooser.Pages != null ? zombieChooser.Pages.Count : 0;
    }

    public UIPlantCardNC GetPlantCardInfo(PlantType plantType)
    {
        if (seedChooser == null || plantType == PlantType.Nope)
            return null;

        UIPlantCardNC card = seedChooser.GetCardInfo(plantType);
        if (card != null)
        {
            card.EnsureOwnerSprite();
            return card;
        }

        // The chooser can be inactive in the level selector. Its Awake may not
        // have populated the cached page array yet, so resolve the serialized
        // card hierarchy directly as a read-only fallback.
        UIPlantCardNC[] sceneCards = seedChooser.GetComponentsInChildren<UIPlantCardNC>(true);
        for (int i = 0; i < sceneCards.Length; i++)
        {
            if (sceneCards[i] != null && sceneCards[i].CardPlantType == plantType)
            {
                sceneCards[i].EnsureOwnerSprite();
                return sceneCards[i];
            }
        }

        return null;
    }

    public bool UnlockPlantCard(PlantType plantType)
    {
        UIPlantCardNC card = GetPlantCardInfo(plantType);
        if (card == null)
            return false;

        card.isForCreate = false;
        card.IsUnLock = true;
        return true;
    }

    public UIPlantCardNC[] GetPlantCardInfos(int page)
    {
        return seedChooser != null ? seedChooser.GetCardInfos(page) : null;
    }

    public UIPlantCardNC[] GetZombieCardInfos(int page)
    {
        return zombieChooser != null ? zombieChooser.GetCardInfos(page) : null;
    }
}
