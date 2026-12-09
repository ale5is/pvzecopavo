public class PoolCleaner : LawnMower
{
	protected override bool CanInWater => true;

	protected override void InWaterChangeEvent()
	{
		if (animator == null)
			return;

		if (base.InWater)
			animator.Play("water");
		else
			animator.Play("PoolCleaner");
	}

	protected override void KillZombieEvent()
	{
		if (animator != null)
			animator.SetInteger("Change", 1);
	}

	protected override void LaunchEvent()
	{
		if (AudioManager.Instance != null &&
			GameManager.Instance != null &&
			GameManager.Instance.AudioConf != null &&
			GameManager.Instance.AudioConf.Poolcleaner != null)
		{
			eFAudio = AudioManager.Instance.PlayEFAudio(
				GameManager.Instance.AudioConf.Poolcleaner,
				base.transform.position
			);
		}
	}

	protected override void UpdateEvent()
	{
		if (IsRun && animator != null &&
			animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f)
		{
			animator.SetInteger("Change", 0);
		}
	}
}
