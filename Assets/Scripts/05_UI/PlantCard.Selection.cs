using SocketSave;
using UnityEngine;

public partial class PlantCard
{
    public void WantPlaceThis()
    {
        secondClick = true;
        SelectorSelected = true;
        if (!isStarted)
        {
            return;
        }
        if (!WantPlace)
        {
            seedBankContext.CancelAllCardPlacement(cancelSelection: false);
        }
        SelectorSelected = true;
        if (isChoosed)
        {
            if (cardState == CardState.CanPlace)
            {
                if (!WantPlace)
                {
                    WantPlace = true;
                    Shovel.Instance.CancelShovel();
                    Glove.Instance.CancelShovel();
                }
                if (plant != null && plant.BasePlant != PlantType.Nope)
                {
                    MapManager.Instance.PlantFlash(plant.BasePlant);
                }
            }
        }
        else
        {
            seedBankContext.CancelCardSelection();
        }
    }
    public void AddChoose(UIPlantCardNC nC)
    {
        if (nC == null)
        {
            return;
        }
        isImitater = false;
        grayImg.material.SetInt("_OpenGray", 0);
        ImgRenderer.material.SetInt("_OpenGray", 0);
        myPlantCard = nC;
        isChoosed = true;
        if (nC.CardPlantType == PlantType.Imitater)
        {
            isImitater = true;
            grayImg.material.SetInt("_OpenGray", 1);
            ImgRenderer.material.SetInt("_OpenGray", 1);
            PlantCard preCard = seedBankContext.GetPreviousCard(this);
            if (preCard != null)
            {
                UIPlantCardNC plantNc = seedBankContext.GetPlantCardInfo(preCard.CardPlantType);
                if (plantNc == null || PlantManager.Instance.IsZombiePlant(plantNc.CardPlantType))
                {
                    myPlantCard = SeedChooser.Instance.GetCardInfo(1);
                }
                else
                {
                    myPlantCard = plantNc;
                }
            }
            else
            {
                myPlantCard = SeedChooser.Instance.GetCardInfo(1);
            }
        }
        CDTime = myPlantCard.CDTime;
        NeedSun = myPlantCard.NeedNum;
        isNeedSun = myPlantCard.isNeedSun;
        CardPlantType = myPlantCard.CardPlantType;
        CardZombieType = myPlantCard.CardZombieType;
        grayImg.sprite = myPlantCard.OwnerSprite;
        ImgRenderer.sprite = myPlantCard.OwnerSprite;
        WantSunText.text = myPlantCard.NeedNum.ToString();
        if (isImitater)
        {
            myPlantCard = seedBankContext.GetPlantCardInfo(PlantType.Imitater);
        }
        if (IsDropType)
        {
            NeedSun = 0;
            WantSunText.text = "";
        }
        else if (LV.Instance.LvSpStates.Contains(LVSpState.FreeDay))
        {
            NeedSun = 0;
            WantSunText.text = "0";
        }
    }
    public void ClearChoose()
    {
        seedBankContext.ClearCardChoice(myPlantCard, this);

        if (BattlePlayerList.Instance != null &&
            GameManager.Instance != null &&
            GameManager.Instance.LocalPlayerSave != null)
        {
            BattlePlayerList.Instance.CancelCard(
                GameManager.Instance.LocalPlayerSave.playerName,
                CardId
            );
        }

        ImgRenderer.sprite = sprite;
        grayImg.sprite = sprite;
        WantSunText.text = "";
        isChoosed = false;

        if (GameManager.Instance.isClient)
        {
            OnlineNetworkClient.Instance.SelectCard(
                SeedBankSelectionMessageFactory.CreateClientMessage(
                    CardPlantType, CardZombieType, true, false, CardId));
        }

        if (GameManager.Instance.isServer)
        {
            OnlineNetworkServer.Instance.SelectCard(
                SeedBankSelectionMessageFactory.CreateHostMessage(
                    GameManager.Instance.LocalPlayerSave.playerName,
                    CardPlantType, CardZombieType, true, false, CardId));
        }
    }
    public void ClearChoose(bool noAnimation)
    {
        if (myPlantCard != null)
        {
            myPlantCard.IsChoosed = false;
        }
    }
    public void ClearChooseOk()
    {
        CDTime = 0f;
        NeedSun = 0;
        myPlantCard.IsChoosed = false;
        CardPlantType = PlantType.Nope;
    }
}
