using System.Collections;
using UnityEngine;

public partial class PlantCard
{
    private IEnumerator SkyDown(float downTargetPosY)
    {
        while (base.transform.position.y > downTargetPosY)
        {
            yield return null;
            base.transform.Translate(new Vector2(0f, -0.5f) * Time.deltaTime);
        }
        if (CardZombieType != ZombieType.Nope)
        {
            ZombieManager.Instance.OutGround(CardZombieType, base.transform.position, null, needArm: false, isHyp: false, purple: false);
            seedBankContext.RemoveDropCard(this);
        }
    }
    private IEnumerator Disappear()
    {
        yield return new WaitForSeconds(15f);
        if (!WantPlace)
        {
            ImgRenderer.color = new Color(0.5f, 0.5f, 0.5f);
        }
        yield return new WaitForSeconds(0.5f);
        if (!WantPlace)
        {
            ImgRenderer.color = Color.white;
        }
        yield return new WaitForSeconds(0.5f);
        if (!WantPlace)
        {
            ImgRenderer.color = new Color(0.5f, 0.5f, 0.5f);
        }
        yield return new WaitForSeconds(0.5f);
        if (!WantPlace)
        {
            ImgRenderer.color = Color.white;
        }
        yield return new WaitForSeconds(0.5f);
        if (!WantPlace)
        {
            ImgRenderer.color = new Color(0.5f, 0.5f, 0.5f);
        }
        yield return new WaitForSeconds(0.5f);
        if (!WantPlace)
        {
            ImgRenderer.color = Color.white;
        }
        yield return new WaitForSeconds(0.5f);
        DropNeedDes = true;
        if (!WantPlace)
        {
            seedBankContext.RemoveDropCard(this);
        }
    }
    private IEnumerator DoJump(bool isLeft, float x)
    {
        Vector3 startPos = base.transform.position;
        if (isLeft)
        {
            x = 0f - x;
        }
        float speed = 0f;
        float scale = base.transform.localScale.y;
        base.transform.localScale = new Vector3(0.1f, 0.1f);
        boxCollider.enabled = false;
        while (base.transform.localScale.y < scale)
        {
            yield return null;
            if (Time.timeScale > 0f)
            {
                base.transform.localScale += new Vector3(Time.deltaTime * 8f, Time.deltaTime * 8f);
                speed += 0.1f;
                base.transform.Translate(new Vector3(x * Time.deltaTime, speed * Time.deltaTime, 0f));
            }
        }
        boxCollider.enabled = true;
        base.transform.localScale = new Vector3(scale, scale);
        while ((double)base.transform.position.y >= (double)startPos.y - 0.2)
        {
            yield return null;
            if (Time.timeScale > 0f)
            {
                speed -= 0.08f;
                base.transform.Translate(new Vector3(x * Time.deltaTime, speed * Time.deltaTime, 0f));
            }
        }
    }
}
