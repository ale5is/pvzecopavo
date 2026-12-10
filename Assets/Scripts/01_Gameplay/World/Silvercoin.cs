using UnityEngine;

public class Silvercoin : Allcoin
{
	protected override AudioClip sound =>
		GameManager.Instance != null && GameManager.Instance.AudioConf != null
			? GameManager.Instance.AudioConf.ClickCoin
			: null;

	protected override int money => 10;

	protected override AudioClip dropSound =>
		GameManager.Instance != null && GameManager.Instance.AudioConf != null
			? GameManager.Instance.AudioConf.DropCoin
			: null;

	protected override GameObject Prefab =>
		GameManager.Instance != null && GameManager.Instance.GameConf != null
			? GameManager.Instance.GameConf.Silvercoin
			: null;
}
