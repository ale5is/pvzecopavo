using System.Collections;
using SocketSave;
using UnityEngine;

public abstract partial class ZombieBase
{
    public void ChangeLine()
	{
		if (!GameManager.Instance.isClient && changeLineCoroutine == null)
		{
			int num = ((GetCurrentMap().MapGridNum.y - 1 == CurrLine) ? (CurrLine - 1) : ((CurrLine == 0) ? (CurrLine + 1) : ((Random.Range(0, 2) != 1) ? (CurrLine + 1) : (CurrLine - 1))));
			if (GameManager.Instance.isServer)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Zombie;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 3;
				synItem.SynCode[2] = (byte)num;
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
			changeLineCoroutine = StartCoroutine(MovetoLine(num));
		}
	}

    public bool ContainLine(int line)
	{
		if (line == CurrLine)
		{
			return true;
		}
		return InMoreLines.Contains(line);
	}

    public void DirctInWater()
	{
		if (needInWater && !InWater)
		{
			Shadow.enabled = false;
			WaterMask.enabled = true;
			InWater = true;
			going = false;
			BaseTransform.transform.localPosition = new Vector3(BaseTransform.localPosition.x, TargetBaseY - InWaterDepth);
		}
	}

    public void DirctOutWater()
	{
		Shadow.enabled = true;
		WaterMask.enabled = false;
		InWater = false;
		going = false;
	}

    protected virtual void EatEnterCheck()
	{
		if (isHypno)
		{
			if (NextGrid != null && NextGrid.CurrPlantBase != null && (NextGrid.CurrPlantBase.ZombieCanEat || (!NextGrid.CurrPlantBase.ZombieCanEat && CanEatDontEat)) && NextGrid.Cage == null && NextGrid.CurrPlantBase.isHypno && Mathf.Abs(base.transform.position.x - NextGrid.Position.x) < NextGridAttackDis * BodyScale && Mathf.Abs(base.transform.position.y - NextGrid.Position.y) < 0.2f)
			{
				AttackGrid = NextGrid;
				State = ZombieState.Attack;
				return;
			}
			if (CurrGrid.CurrPlantBase != null && (CurrGrid.CurrPlantBase.ZombieCanEat || (!CurrGrid.CurrPlantBase.ZombieCanEat && CanEatDontEat)) && CurrGrid.Cage == null && CurrGrid.CurrPlantBase.isHypno && ((IsFacingLeft && base.transform.position.x - CurrGrid.Position.x >= 0f) || (!IsFacingLeft && base.transform.position.x - CurrGrid.Position.x <= 0f)) && Mathf.Abs(base.transform.position.x - CurrGrid.Position.x) < 0.6f && Mathf.Abs(base.transform.position.y - CurrGrid.Position.y) < 0.2f)
			{
				AttackGrid = CurrGrid;
				State = ZombieState.Attack;
				return;
			}
			hypnoAttackTarget = ZombieManager.Instance.GetZombieByLineMinDistance(currGrid.Point.y, base.transform.position, IsFacingLeft, !isHypno);
			if (hypnoAttackTarget != null && ((Vector2)hypnoAttackTarget.transform.position - (Vector2)base.transform.position).sqrMagnitude <= 0.4f * 0.4f)
			{
				AttackGrid = null;
				State = ZombieState.Attack;
			}
			else
			{
				hypnoAttackTarget = null;
			}
		}
		else if (NextGrid != null && NextGrid.CurrPlantBase != null && (NextGrid.CurrPlantBase.ZombieCanEat || (!NextGrid.CurrPlantBase.ZombieCanEat && CanEatDontEat)) && NextGrid.Cage == null && !NextGrid.CurrPlantBase.isHypno && Mathf.Abs(base.transform.position.x - NextGrid.Position.x) < NextGridAttackDis * BodyScale && Mathf.Abs(base.transform.position.y - NextGrid.Position.y) < 0.2f)
		{
			AttackGrid = NextGrid;
			State = ZombieState.Attack;
		}
		else if (CurrGrid.CurrPlantBase != null && (CurrGrid.CurrPlantBase.ZombieCanEat || (!CurrGrid.CurrPlantBase.ZombieCanEat && CanEatDontEat)) && CurrGrid.Cage == null && !CurrGrid.CurrPlantBase.isHypno && ((IsFacingLeft && base.transform.position.x - CurrGrid.Position.x >= 0f) || (!IsFacingLeft && base.transform.position.x - CurrGrid.Position.x <= 0f)) && Mathf.Abs(base.transform.position.x - CurrGrid.Position.x) < 0.6f && Mathf.Abs(base.transform.position.y - CurrGrid.Position.y) < 0.2f)
		{
			AttackGrid = CurrGrid;
			State = ZombieState.Attack;
		}
		else
		{
			hypnoAttackTarget = ZombieManager.Instance.GetZombieByLineMinDistance(currGrid.Point.y, base.transform.position, IsFacingLeft, !isHypno);
			if (hypnoAttackTarget != null && ((Vector2)hypnoAttackTarget.transform.position - (Vector2)base.transform.position).sqrMagnitude <= 0.4f * 0.4f)
			{
				AttackGrid = null;
				State = ZombieState.Attack;
			}
			else
			{
				hypnoAttackTarget = null;
			}
		}
	}

    protected virtual void EatOutCheck()
	{
		if (isHypno)
		{
			if (hypnoAttackTarget != null)
			{
				if (hypnoAttackTarget.Hp <= 0 || !hypnoAttackTarget.collider2d.enabled || ((Vector2)hypnoAttackTarget.transform.position - (Vector2)base.transform.position).sqrMagnitude > 0.4f * 0.4f)
				{
					State = ZombieState.Walk;
					hypnoAttackTarget = null;
				}
			}
			else if (AttackGrid != null && (AttackGrid.CurrPlantBase == null || AttackGrid.Cage != null || (AttackGrid.CurrPlantBase != null && !AttackGrid.CurrPlantBase.ZombieCanEat) || (AttackGrid.CurrPlantBase != null && !AttackGrid.CurrPlantBase.isHypno)))
			{
				State = ZombieState.Walk;
				AttackGrid = null;
			}
		}
		else if (hypnoAttackTarget != null)
		{
			if (hypnoAttackTarget.Hp <= 0 || !hypnoAttackTarget.collider2d.enabled || ((Vector2)hypnoAttackTarget.transform.position - (Vector2)base.transform.position).sqrMagnitude > 0.4f * 0.4f)
			{
				State = ZombieState.Walk;
				hypnoAttackTarget = null;
			}
		}
		else if (AttackGrid != null && (AttackGrid.CurrPlantBase == null || AttackGrid.Cage != null || (AttackGrid.CurrPlantBase != null && !AttackGrid.CurrPlantBase.ZombieCanEat) || (AttackGrid.CurrPlantBase != null && AttackGrid.CurrPlantBase.isHypno)))
		{
			State = ZombieState.Walk;
			AttackGrid = null;
		}
		if (State == ZombieState.Attack && AttackGrid != null && ((AttackGrid == NextGrid && Mathf.Abs(base.transform.position.x - NextGrid.Position.x) > 0.85f) || (AttackGrid == CurrGrid && NextGrid != CurrGrid && Mathf.Abs(base.transform.position.x - CurrGrid.Position.x) > 0.6f)))
		{
			State = ZombieState.Walk;
			AttackGrid = null;
		}
	}

    private void Move()
	{
		if (Speed == 0f || SpeedRate == 0f || CurrGrid == null)
		{
			return;
		}
		Grid gridByWorldPos = MapManager.Instance.GetGridByWorldPos(CurrMap, base.transform.position, CurrLine);
		if (gridByWorldPos == null)
		{
			return;
		}
		CurrGrid = gridByWorldPos;
		if (needInWater && (!dontChangeState || (dontCgStCanInwater && dontChangeState)))
		{
			bool flag = false;
			bool flag2 = false;
			if (!going && (NextGrid == null || !NextGrid.isWaterGrid || NextGrid.IsIce))
			{
				if (IsFacingLeft && CurrGrid.Position.x - base.transform.position.x > OutWaterDistance)
				{
					flag = true;
				}
				else if (!IsFacingLeft && base.transform.position.x - CurrGrid.Position.x > OutWaterDistance)
				{
					flag = true;
				}
			}
			if (!flag && !going && CurrGrid.isWaterGrid && !CurrGrid.IsIce)
			{
				if (IsFacingLeft && base.transform.position.x - currGrid.Position.x < InWaterDistance)
				{
					if (InWaterDistance > 0f)
					{
						flag2 = true;
					}
					else if (NextGrid != null && NextGrid.isWaterGrid && !NextGrid.IsIce)
					{
						flag2 = true;
					}
				}
				else if (!IsFacingLeft && currGrid.Position.x - base.transform.position.x < InWaterDistance)
				{
					if (InWaterDistance > 0f)
					{
						flag2 = true;
					}
					else if (NextGrid != null && NextGrid.isWaterGrid && !NextGrid.IsIce)
					{
						flag2 = true;
					}
				}
				if (!flag2)
				{
					if (lastGrid != null && lastGrid.isWaterGrid && !lastGrid.IsIce && ((IsFacingLeft && base.transform.position.x > currGrid.Position.x) || (!IsFacingLeft && base.transform.position.x < currGrid.Position.x)))
					{
						flag2 = true;
					}
					else if (NextGrid != null && NextGrid.isWaterGrid && !NextGrid.IsIce && ((IsFacingLeft && base.transform.position.x < currGrid.Position.x) || (!IsFacingLeft && base.transform.position.x > currGrid.Position.x)))
					{
						flag2 = true;
					}
				}
			}
			if (flag)
			{
				if (InWater && (NextGrid == null || !NextGrid.isOccupied))
				{
					StartCoroutine(MoveOutWater());
				}
			}
			else if (flag2 && !InWater)
			{
				StartCoroutine(MoveInWater());
			}
		}
		if (!going)
		{
			EatEnterCheck();
		}
		if (State == ZombieState.Attack && CanUseLadder && !dontChangeState && AttackGrid != null && ((IsFacingLeft && AttackGrid.HaveRightLadder) || (!IsFacingLeft && AttackGrid.HaveLeftLadder)))
		{
			StartCoroutine(UpLadder());
		}
		if (State != ZombieState.Walk)
		{
			return;
		}
		if (!dontChangeState && NextGrid != null && NextGrid.needChangeLine && changeLineCoroutine == null && Mathf.Abs(NextGrid.Position.x - base.transform.position.x) < 1.45f && needChangeLine)
		{
			ChangeLine();
		}
		if (IsFacingLeft && base.transform.position.x < CurrMap.EndLine)
		{
			if (!isHypno)
			{
				if (!GameManager.Instance.isClient && !IsCriticalState)
				{
					if (LV.Instance.CurrLVType == LVType.IZombie)
					{
						CleanerDead();
					}
					else
					{
						LVManager.Instance.ZombieGameOver(base.transform.position);
					}
				}
			}
			else if (IsFacingLeft)
			{
				GoBack();
			}
		}
		else
		{
			if (ZombieManager.Instance.ZombieDontMove)
			{
				return;
			}
			float num = 0f;
			if (SkyManager.Instance.WindScale > 0)
			{
				num = ((!SkyManager.Instance.WindTowardRight) ? (num + (float)SkyManager.Instance.WindScale * 0.01f * Time.deltaTime) : (num - (float)SkyManager.Instance.WindScale * 0.01f * Time.deltaTime));
				if (CurrMap.IsFacingLeft)
				{
					num *= -1f;
				}
			}
			if (!CanBlowBack)
			{
				num = 0f;
			}
			if (anCanMove)
			{
				float num2 = 1.33f * Time.deltaTime / (Speed / SpeedRate);
				num2 += num;
				if (num2 < 0f)
				{
					num2 = 0f;
				}
				base.transform.position = Vector2.MoveTowards(base.transform.position, MoveTarget, num2);
			}
			else if (SkyManager.Instance.WindScale > 0)
			{
				base.transform.position = Vector2.MoveTowards(base.transform.position, MoveTarget, num);
			}
		}
	}

    private IEnumerator MoveInWater()
	{
		going = true;
		Shadow.enabled = false;
		float Y = 0f - (TargetBaseY + InWaterDepth / 2f);
		while (BaseTransform.localPosition.y > Y)
		{
			yield return null;
			BaseTransform.Translate(new Vector2(0f, -5f) * Time.deltaTime);
		}
		WaterMask.enabled = true;
		while (BaseTransform.localPosition.y > TargetBaseY - InWaterDepth)
		{
			yield return null;
			BaseTransform.Translate(new Vector2(0f, -5f) * Time.deltaTime);
		}
		BaseTransform.localPosition = new Vector3(BaseTransform.localPosition.x, TargetBaseY - InWaterDepth);
		InWater = true;
		yield return new WaitForFixedUpdate();
		GameObject splashPrefab = GameManager.Instance != null && GameManager.Instance.GameConf != null ? GameManager.Instance.GameConf.Splash : null;
		Splash component = GetPooledEffect<Splash>(splashPrefab, "water splash");
		if (component != null)
		{
			component.CreateInit(new Vector2(base.transform.position.x, CurrGrid.Position.y), CurrGrid.Point.y);
			component.transform.localScale = SplashScale;
		}
		if (AudioManager.Instance != null && GameManager.Instance != null && GameManager.Instance.AudioConf != null)
		{
			if (Random.Range(1, 3) == 1)
				AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.DropWater, base.transform.position);
			else
				AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.ZombieEnteringWater, base.transform.position);
		}
		going = false;
	}

    private IEnumerator MoveOutWater()
	{
		going = true;
		WaterMask.enabled = false;
		if (WhiteWater != null)
		{
			WhiteWater.gameObject.SetActive(value: false);
		}
		while (BaseTransform.localPosition.y < TargetBaseY)
		{
			yield return null;
			BaseTransform.Translate(new Vector2(0f, 5f) * Time.deltaTime);
		}
		BaseTransform.localPosition = new Vector3(BaseTransform.localPosition.x, TargetBaseY);
		Shadow.enabled = true;
		InWater = false;
		going = false;
	}

    private IEnumerator MovetoLine(int line)
	{
		Grid grid = null;
		if (State != ZombieState.Dead)
		{
			grid = MapManager.Instance.GetGridByWorldPos(base.transform.position, line);
		}
		if (grid == null)
		{
			yield break;
		}
		State = ZombieState.Walk;
		collider2d.enabled = false;
		dontChangeState = true;
		int last2 = Sorting.sortingOrder % 100;
		if (InWater && !grid.isWaterGrid)
		{
			StartCoroutine(MoveOutWater());
		}
		if (InWater && !grid.isWaterGrid)
		{
			going = true;
			while (base.transform.position.y < grid.Position.y)
			{
				yield return null;
				base.transform.Translate(new Vector2(0f, 2f) * Time.deltaTime);
			}
			Shadow.enabled = true;
			going = false;
		}
		if (line > CurrLine)
		{
			SetSortingOrder(FixedInfo.GetBaseSort(line) + last2 + 100);
			Shadow.sortingOrder = FixedInfo.GetBaseSort(line) + 10;
			WaterMask.frontSortingOrder = Sorting.sortingOrder;
			WaterMask.backSortingOrder = Sorting.sortingOrder - 1;
			while (base.transform.position.y > grid.Position.y)
			{
				yield return null;
				base.transform.Translate(new Vector2(0f, -2f) * Time.deltaTime);
			}
		}
		else
		{
			while (base.transform.position.y < grid.Position.y)
			{
				yield return null;
				base.transform.Translate(new Vector2(0f, 2f) * Time.deltaTime);
			}
			SetSortingOrder(FixedInfo.GetBaseSort(line) + last2 + 100);
			Shadow.sortingOrder = FixedInfo.GetBaseSort(line) + 10;
			WaterMask.frontSortingOrder = Sorting.sortingOrder;
			WaterMask.backSortingOrder = Sorting.sortingOrder - 1;
		}
		dontChangeState = false;
		CurrGrid = grid;
		State = ZombieState.Walk;
		changeLineCoroutine = null;
		collider2d.enabled = true;
	}

    protected void ResetMoveTarget()
	{
		if (nextGrid == null)
		{
			if (IsFacingLeft)
			{
				MoveTarget = new Vector2(-50f, currGrid.Position.y);
			}
			else
			{
				MoveTarget = new Vector2(50f, currGrid.Position.y);
			}
		}
		else if (currGrid.isSlope)
		{
			if (nextGrid.isSlope)
			{
				MoveTarget = new Vector2((currGrid.Position.x + nextGrid.Position.x) / 2f, (currGrid.Position.y + nextGrid.Position.y) / 2f);
			}
			else
			{
				MoveTarget = new Vector2((currGrid.Position.x + nextGrid.Position.x) / 2f, nextGrid.Position.y);
			}
		}
		else if (nextGrid.isSlope)
		{
			MoveTarget = new Vector2((currGrid.Position.x + nextGrid.Position.x) / 2f, currGrid.Position.y);
		}
		else
		{
			MoveTarget = new Vector2((currGrid.Position.x + nextGrid.Position.x) / 2f, nextGrid.Position.y);
		}
		if (IsFacingLeft)
		{
			MoveTarget -= new Vector2(0.05f, 0f);
		}
		else
		{
			MoveTarget += new Vector2(0.05f, 0f);
		}
	}

    public void TeleportTo(Vector2 pos, bool synClient = false)
	{
		if (synClient || !GameManager.Instance.isClient)
		{
			base.transform.position = pos;
			CurrMap = MapManager.Instance.GetCurrMap(base.transform.position);
			cachedMapIndex = MapManager.Instance.GetMapIndex(CurrMap);
			CurrGrid = MapManager.Instance.GetGridByWorldPos(pos);
			int num = Sorting.sortingOrder % 100;
			SetSortingOrder(FixedInfo.GetBaseSort(CurrLine) + num + 100);
			Shadow.sortingOrder = FixedInfo.GetBaseSort(CurrLine) + 10;
			WaterMask.frontSortingOrder = Sorting.sortingOrder;
			WaterMask.backSortingOrder = Sorting.sortingOrder - 1;
			if (GameManager.Instance.isServer)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Zombie;
				synItem.SynCode[0] = 0;
				synItem.SynCode[1] = 5;
				synItem.Twofloat = pos;
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}
	}

    private IEnumerator UpLadder()
	{
		State = ZombieState.Walk;
		dontChangeState = true;
		going = true;
		Shadow.enabled = false;
		if (InWater)
		{
			InWater = false;
		}
		Vector2 dir = (AttackGrid.Position + new Vector2(0f, 1.1f) - new Vector2(base.transform.position.x, base.transform.position.y)).normalized;
		while (base.transform.position.y < CurrGrid.Position.y + 1.1f)
		{
			yield return null;
			base.transform.Translate(2f * SpeedRate * Time.deltaTime * dir);
		}
		while (base.transform.position.y > CurrGrid.Position.y)
		{
			yield return null;
			base.transform.Translate(Vector2.down * Time.deltaTime * 2f * SpeedRate);
		}
		if (!InWater)
		{
			Shadow.enabled = true;
		}
		going = false;
		dontChangeState = false;
		ResetAnimationSpeed();
	}
}
