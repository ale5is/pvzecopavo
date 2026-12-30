using System.Collections;
using UnityEngine;

public partial class PlantCard
{
    private void CDEnter()
    {
        if (!CanPlace && CdCoroutine == null)
        {
            mask.localScale = new Vector3(mask.localScale.x, 2.2f);
            currTimeForCd = CDTime;
            CdCoroutine = StartCoroutine(CalCD());
        }
    }
    private IEnumerator CalCD()
    {
        float i = 1f;
        if (seedBankContext.IsCooldownDown)
        {
            i = 1.3f;
        }
        float calCD = 2.2f / CDTime * 0.05f * i;
        while (currTimeForCd >= 0f)
        {
            yield return new WaitForSeconds(0.05f);
            if (LVManager.Instance.IsRestTime)
            {
                mask.localScale = new Vector3(mask.localScale.x, mask.localScale.y - calCD * 2f);
                currTimeForCd -= 0.05f * i * 2f;
            }
            else
            {
                mask.localScale = new Vector3(mask.localScale.x, mask.localScale.y - calCD);
                currTimeForCd -= 0.05f * i;
            }
        }
        CdCoroutine = null;
        CanPlace = true;
    }
    private void CheckState()
    {
        if (isStarted)
        {
            float sunNum = PlayerManager.Instance.GetSunNum(isNeedSun, GameManager.Instance.LocalPlayerSave.playerName);
            if (canPlace && sunNum >= (float)NeedSun)
            {
                CardState = CardState.CanPlace;
            }
            else if (!canPlace && sunNum >= (float)NeedSun)
            {
                CardState = CardState.NotCD;
            }
            else if (canPlace && sunNum < (float)NeedSun)
            {
                CardState = CardState.NotSun;
            }
            else if (!canPlace && sunNum < (float)NeedSun)
            {
                CardState = CardState.NotAll;
            }
        }
    }
    public void CDTo(float cd)
    {
        if (CdCoroutine != null)
        {
            StopCoroutine(CdCoroutine);
        }
        CdCoroutine = null;
        CanPlace = false;
        currTimeForCd = cd;
    }
}
