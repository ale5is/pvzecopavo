using System.Collections;
using UnityEngine;

public partial class PlantCard
{
    private void InstantiatePlantZombie()
    {
        if (CardPlantType != PlantType.Nope && plant == null)
        {
            if (PlantManager.Instance == null)
                return;

            plant = PlantManager.Instance.GetNewPlant(CardPlantType);
            if (plant != null)
                plant.InitForCreate(inGrid: false, null, isImitater);
        }
        else if (CardZombieType != ZombieType.Nope && zombie == null)
        {
            if (ZombieManager.Instance == null)
                return;

            zombie = ZombieManager.Instance.GetNewZombie(CardZombieType);
            if (zombie != null)
                zombie.CreateInit(inGrid: false, null, IsRat);
        }
    }
    private void InitForAll()
    {
        isRat = false;
        CanUnChoose = true;
        canPlace = true;
        isChoosed = false;
        IsDropType = false;
        isFromSky = false;
        DropNeedDes = false;
        SelectorSelected = false;
        boxCollider = base.transform.GetComponent<BoxCollider2D>();
        WantSunText = base.transform.Find("SunNumText").GetComponent<TextMesh>();
        sprite = ImgRenderer.sprite;
        grayImg.enabled = true;
        mask.gameObject.SetActive(value: true);
        ImgRenderer.maskInteraction = SpriteMaskInteraction.None;
    }
    public void CardSlotInit()
    {
        InitForAll();
        PlayerManager.Instance.AddSunNumUpdateActionListener(CheckState);
        LVManager.Instance.AddLVStartActionListenr(OnLVStartAction);
    }
    public void InitForSky(float downTargetPosY, Vector3 SpawnPos)
    {
        InitForAll();
        IsDropType = true;
        isFromSky = true;
        this.downTargetPosY = downTargetPosY;
        base.transform.position = SpawnPos;
        StartCoroutine(SkyDown(downTargetPosY));
        StartCoroutine(Disappear());
    }
    public void InitForBelt()
    {
        InitForAll();
        IsDropType = true;
        grayImg.enabled = false;
        mask.gameObject.SetActive(value: false);
        ImgRenderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
    }
    public void InitForDrop(Vector2 pos, bool isLeft, float x)
    {
        InitForAll();
        IsDropType = true;
        base.transform.position = pos;
        StartCoroutine(DoJump(isLeft, x));
        StartCoroutine(Disappear());
    }
    private void OnLVStartAction()
    {
        if (CDTime <= 7.5f || !LV.Instance.StartCardCd)
        {
            CanPlace = true;
        }
        else
        {
            CanPlace = false;
        }
        CheckState();
        if (SelectorSelected)
        {
            SelectorSelected = false;
            seedBankContext.CancelCardSelection();
            CancelPlace();
        }
    }
}
