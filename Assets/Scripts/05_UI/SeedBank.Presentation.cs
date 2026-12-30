using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class SeedBank
{
    public void RegisterCardAnimation(UIPlantCardAnimation animation)
    {
        if (animation == null)
            return;

        if (uICardAnims == null)
            uICardAnims = new List<UIPlantCardAnimation>();

        if (CardSelectionPresentation != null)
        {
            CardSelectionPresentation.RegisterAnimation(uICardAnims, animation);
            if (CardSelectionPresentation is ISeedBankCardAnimationRegistry registry)
                registry.RegisterCardAnimation(animation);
        }
        else if (!uICardAnims.Contains(animation))
            uICardAnims.Add(animation);
    }
    public void UnregisterCardAnimation(UIPlantCardAnimation animation)
    {
        if (uICardAnims == null || animation == null)
            return;

        if (CardSelectionPresentation != null)
        {
            CardSelectionPresentation.UnregisterAnimation(uICardAnims, animation);
            if (CardSelectionPresentation is ISeedBankCardAnimationRegistry registry)
                registry.UnregisterCardAnimation(animation);
        }
        else
            uICardAnims.Remove(animation);
    }
    public void ClearCardAnimations()
    {
        if (uICardAnims == null)
            uICardAnims = new List<UIPlantCardAnimation>();

        if (CardSelectionPresentation != null)
        {
            CardSelectionPresentation.ClearAnimations(uICardAnims);
            return;
        }

        for (int i = uICardAnims.Count - 1; i >= 0; i--)
        {
            if (uICardAnims[i] != null)
                uICardAnims[i].DestroyThis();
        }

        uICardAnims.Clear();
    }
    public void UpdateSeedBankType(SeedBankType type)
    {
        if (UIManager.Instance != null)
            UIManager.Instance.SetChooserType(type);

        switch (type)
        {
            case SeedBankType.SunBank:
                if (seedBank != null)
                    seedBank.sprite = SunBankSpite;

                if (MoonBank != null)
                {
                    MoonBank.transform.localScale =
                        Vector3.zero;

                    MoonBank.transform.localPosition =
                        new Vector3(
                            0.65f,
                            MoonBank.transform.localPosition.y
                        );
                }

                break;

            case SeedBankType.MoonBank:
                if (seedBank != null)
                    seedBank.sprite = MoonBankSpite;

                if (MoonBank != null)
                {
                    MoonBank.transform.localScale =
                        Vector3.one;

                    MoonBank.transform.localPosition =
                        new Vector3(
                            0.65f,
                            MoonBank.transform.localPosition.y
                        );
                }

                break;

            case SeedBankType.SunAndMoonBank:
                if (seedBank != null)
                    seedBank.sprite = SunAndMoonBankSpite;

                if (MoonBank != null)
                {
                    MoonBank.transform.localScale =
                        Vector3.one;

                    MoonBank.transform.localPosition =
                        new Vector3(
                            -0.5f,
                            MoonBank.transform.localPosition.y
                        );
                }

                break;
        }
    }
    public void UpdateSunNum(string sunNum)
    {
        ResourcePresentation?.SetSunAmount(sunNum);
    }
    public void UpdateMoonNum(string moonNum)
    {
        ResourcePresentation?.SetMoonAmount(moonNum);
    }
    public void StartMove(SeedBankType type)
    {
        if (LV.Instance == null || GameManager.Instance == null)
            return;

        if (LV.Instance.LvSpStates != null &&
            LV.Instance.LvSpStates.Contains(LVSpState.RainPlant))
        {
            if (!GameManager.Instance.isClient)
                StartCoroutine(RainCardSpawner());
            return;
        }

        if (LV.Instance.CurrBankType == BankType.ConveryorBelt)
        {
            if (AuxiliaryPresentation != null && AuxiliaryPresentation.HasConveyorBelt)
                AuxiliaryPresentation.StartConveyorMove();
        }
        else
        {
            UpdateSeedBankType(type);
            transform.localScale = new Vector3(1.1f, 1.1f);
            StartCoroutine(DoMove(5.1f));
        }

        if (LV.Instance.CurrBankType == BankType.SlotMachine &&
            AuxiliaryPresentation != null && AuxiliaryPresentation.HasSlotMachine)
            AuxiliaryPresentation.StartSlotMachineMove();
    }
    public void StartMoveBack(bool fade)
    {
        if (LV.Instance == null)
            return;

        if (LV.Instance.CurrBankType == BankType.ConveryorBelt)
        {
            if (AuxiliaryPresentation != null && AuxiliaryPresentation.HasConveyorBelt)
                AuxiliaryPresentation.StartConveyorMoveBack(fade);
        }
        else
        {
            StopAllCoroutines();
            if (fade)
                StartCoroutine(DoMove(6.8f));
            else
            {
                transform.localPosition = new Vector3(
                    transform.localPosition.x,
                    6.8f,
                    transform.localPosition.z);
                transform.localScale = Vector3.zero;
            }
        }

        if (LV.Instance.CurrBankType == BankType.SlotMachine &&
            AuxiliaryPresentation != null && AuxiliaryPresentation.HasSlotMachine)
            AuxiliaryPresentation.StartSlotMachineMoveBack(fade);
    }
    private IEnumerator DoMove(float targetPosY)
    {
        while (
            transform.localPosition.y != targetPosY)
        {
            yield return null;

            transform.localPosition =
                Vector3.MoveTowards(
                    transform.localPosition,
                    new Vector3(
                        transform.localPosition.x,
                        targetPosY,
                        transform.localPosition.z
                    ),
                    Time.deltaTime * 5f
                );
        }
    }
}
