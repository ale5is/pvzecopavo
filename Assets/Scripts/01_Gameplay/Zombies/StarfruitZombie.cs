using UnityEngine;

public class StarfruitZombie : PlantZombie
{
	public Transform creatBulletPos;

	protected override GameObject Prefab => GameManager.Instance.GameConf.StarfruitZombie;

	protected override int attackValue2 => 20;

	protected override void PlantZombieInit()
	{
		StartActionCD(1.4f, isOver: true);
	}

	protected override bool DoAction()
	{
		if (!NormalDontAttackCondition())
		{
			SetAnimChange(11);
			return true;
		}
		return false;
	}

	public override void SpecialAnimEvent1()
	{
		CreateStar(isCheck: false);
		SetAnimChange(12);
	}

	private void CreateStar(bool isCheck)
	{
		GameObject starPrefab = GameManager.Instance != null && GameManager.Instance.GameConf != null ? GameManager.Instance.GameConf.Star : null;
		Star component = GetPooledEffect<Star>(starPrefab, "star projectile");
		if (component == null)
			return;
		component.Init(attackValue2, creatBulletPos.position, -1, Vector2.up, null, isCheck, !isHypno);
		component.transform.SetParent(null);
		Star component2 = GetPooledEffect<Star>(starPrefab, "star projectile");
		if (component2 == null)
			return;
		component2.Init(attackValue2, creatBulletPos.position, -1, Vector2.down, null, isCheck, !isHypno);
		component2.transform.SetParent(null);
		Star component3 = GetPooledEffect<Star>(starPrefab, "star projectile");
		if (component3 == null)
			return;
		if (base.IsFacingLeft)
		{
			component3.Init(attackValue2, creatBulletPos.position, base.CurrGrid.Point.y, Vector2.right, null, isCheck, !isHypno);
		}
		else
		{
			component3.Init(attackValue2, creatBulletPos.position, base.CurrGrid.Point.y, Vector2.left, null, isCheck, !isHypno);
		}
		component3.transform.SetParent(null);
		Star component4 = GetPooledEffect<Star>(starPrefab, "star projectile");
		if (component4 == null)
			return;
		Vector2 dirc = new Vector2(1.5f, 1f);
		if (base.IsFacingLeft)
		{
			dirc = new Vector2(-1.5f, 1f);
		}
		component4.Init(attackValue2, creatBulletPos.position, -1, dirc, null, isCheck, !isHypno);
		component4.transform.SetParent(null);
		Star component5 = GetPooledEffect<Star>(starPrefab, "star projectile");
		if (component5 == null)
			return;
		dirc = new Vector2(1.5f, -1f);
		if (base.IsFacingLeft)
		{
			dirc = new Vector2(-1.5f, -1f);
		}
		component5.Init(attackValue2, creatBulletPos.position, -1, dirc, null, isCheck, !isHypno);
		component5.transform.SetParent(null);
	}
}
