using SaveClass;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class LevelDisPlay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public LvSave lVInfo;

    private ILevelDisplayPresentation presentation;
    private LevelSelector levelSelector;
    private LV lv;
    private bool isLocked;

    private static readonly Color32 LockedColor = new Color32(100, 100, 100, 255);
    private static readonly Color32 SelectedColor = new Color32(150, 150, 150, 255);
    private static readonly Color32 WhiteColor = new Color32(255, 255, 255, 255);

    private void Awake()
    {
        ILevelDisplayPresentation[] providers = GetComponents<MonoBehaviour>()
            .OfType<ILevelDisplayPresentation>().ToArray();
        if (providers.Length == 1)
            presentation = providers[0];
        else
            Debug.LogError("[LevelDisPlay] Expected exactly one same-object level-card presentation provider.", this);

        levelSelector = LevelSelector.Instance;
        lv = LV.Instance;
    }

    public void OpenInit(LvSave info, LvSave lastInfo)
    {
        lVInfo = info;
        isLocked = info != null &&
            lastInfo != null &&
            lastInfo.PassNum <= 0 &&
            lastInfo.HardPNum <= 0;

        presentation?.SetLockVisible(true);
        presentation?.SetCardColor(LockedColor);
        presentation?.SetMapColor(LockedColor);

        if (info == null)
        {
            presentation?.SetLevelText("暂无关卡");
            presentation?.SetCardVisible(false);
            if (NormalSprite.Instance != null)
                presentation?.SetMapSprite(NormalSprite.Instance.YardDay);

            return;
        }

        if (lv == null)
            lv = LV.Instance;

        if (levelSelector == null)
            levelSelector = LevelSelector.Instance;

        if (lv == null || levelSelector == null)
            return;

        lv.LoadLV(
            info.LvId,
            levelSelector.IsEasy,
            onlyInfo: true,
            isRun: false
        );

        if (presentation != null)
        {
            presentation.SetMapSprite(lv.GetLvSprite());

            int seriesId = info.LvId / 10000;
            int categoryId = info.LvId % 10000 / 1000;
            int levelId = info.LvId % 1000 - 1;

            if (categoryId == 1 &&
                seriesId == 1 &&
                NormalSprite.Instance != null &&
                NormalSprite.Instance.YardMiniGame != null &&
                levelId >= 0 &&
                levelId < NormalSprite.Instance.YardMiniGame.Count)
            {
                presentation.SetMapSprite(NormalSprite.Instance.YardMiniGame[levelId]);
            }
        }

        presentation?.SetCardVisible(false);

        if (lv.BootyPlant != PlantType.Nope)
        {
            IChooserPresentation chooser = UIManager.Instance != null
                ? UIManager.Instance.ChooserPresentation
                : null;
            if (presentation != null && chooser != null)
            {
                UIPlantCardNC cardInfo = chooser.GetPlantCardInfo(lv.BootyPlant);

                if (cardInfo != null && cardInfo.OwnerSprite != null)
                {
                    presentation.SetCardSprite(cardInfo.OwnerSprite);
                    presentation.SetCardVisible(true);
                }
                else
                {
                    presentation.SetCardVisible(false);
                }
            }
        }

        presentation?.SetLevelText(lv.LvName);

        if (levelSelector.SelectedLvSave != null &&
            levelSelector.SelectedLvSave.LvId == lVInfo.LvId)
        {
            presentation?.SetSelectionColor(SelectedColor);
        }
        else
        {
            presentation?.SetSelectionColor(WhiteColor);
        }

        if (!isLocked)
        {
            presentation?.SetLockVisible(false);
            presentation?.SetMapColor(WhiteColor);
            presentation?.SetCardColor(WhiteColor);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (lVInfo == null)
            return;

        if (levelSelector == null)
            levelSelector = LevelSelector.Instance;

        if (levelSelector == null)
            return;

        if (isLocked &&
            levelSelector.transform.localScale.x > 0f)
        {
            if (GameManager.Instance != null &&
                GameManager.Instance.AudioConf != null)
            {
                PlayAudio(GameManager.Instance.AudioConf.Buzzer);
            }

            return;
        }

        if (levelSelector.SelectedLvSave == null ||
            levelSelector.SelectedLvSave.LvId != lVInfo.LvId)
        {
            if (eventData != null &&
                GameManager.Instance != null &&
                GameManager.Instance.AudioConf != null)
            {
                PlayAudio(GameManager.Instance.AudioConf.ButtonClick);
            }

            levelSelector.SelectThis(this);

            presentation?.SetSelectionColor(SelectedColor);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (lVInfo != null && !isLocked)
        {
            presentation?.SetSelectionColor(SelectedColor);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (lVInfo != null &&
            levelSelector != null &&
            (levelSelector.SelectedLvSave == null ||
             levelSelector.SelectedLvSave.LvId != lVInfo.LvId))
        {
            presentation?.SetSelectionColor(WhiteColor);
        }
    }

    private void PlayAudio(AudioClip clip)
    {
        if (clip == null || AudioManager.Instance == null)
            return;

        AudioManager.Instance.PlayEFAudio(
            clip,
            transform.position,
            isAll: true
        );
    }
}
