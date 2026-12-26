using System.Collections.Generic;
using UnityEngine;

public class NormalSprite : MonoBehaviour
{
	public static NormalSprite Instance;

	[SerializeField] private NormalSpriteCatalog catalog;

	public NormalSpriteCatalog Catalog => catalog;

	private static readonly List<Sprite> EmptySprites = new List<Sprite>();

	public GameObject SpriteDisplay => catalog != null ? catalog.SpriteDisplay : null;
	public Sprite CheckBox => catalog != null ? catalog.CheckBox : null;
	public Sprite CheckBox2 => catalog != null ? catalog.CheckBox2 : null;
	public Sprite CheckBoxYes => catalog != null ? catalog.CheckBoxYes : null;
	public Sprite CheckBoxYes2 => catalog != null ? catalog.CheckBoxYes2 : null;
	public Sprite CheckBoxNo => catalog != null ? catalog.CheckBoxNo : null;

	public Sprite YardDay => catalog != null ? catalog.YardDay : null;
	public Sprite YardNight => catalog != null ? catalog.YardNight : null;
	public Sprite SwampDay => catalog != null ? catalog.SwampDay : null;
	public Sprite SwampNight => catalog != null ? catalog.SwampNight : null;
	public Sprite CustomYard => catalog != null ? catalog.CustomYard : null;
	public List<Sprite> YardMiniGame => catalog != null && catalog.YardMiniGame != null ? catalog.YardMiniGame : EmptySprites;

	public Sprite Almanac => catalog != null ? catalog.Almanac : null;
	public Sprite Store => catalog != null ? catalog.Store : null;
	public Sprite Shovel => catalog != null ? catalog.Shovel : null;
	public Sprite MoneyBag => catalog != null ? catalog.MoneyBag : null;
	public Sprite Trophy => catalog != null ? catalog.Trophy : null;
	public Sprite ZombieNote => catalog != null ? catalog.ZombieNote : null;
	public Sprite Taco => catalog != null ? catalog.Taco : null;

	public Sprite NoWeather => catalog != null ? catalog.NoWeather : null;
	public Sprite Clear => catalog != null ? catalog.Clear : null;
	public Sprite SmallRain => catalog != null ? catalog.SmallRain : null;
	public Sprite MidRain => catalog != null ? catalog.MidRain : null;
	public Sprite BigRain => catalog != null ? catalog.BigRain : null;
	public Sprite ThunderRain => catalog != null ? catalog.ThunderRain : null;
	public Sprite SmallSnow => catalog != null ? catalog.SmallSnow : null;
	public Sprite MidSnow => catalog != null ? catalog.MidSnow : null;
	public Sprite BigSnow => catalog != null ? catalog.BigSnow : null;
	public Sprite SmallHail => catalog != null ? catalog.SmallHail : null;
	public Sprite MidHail => catalog != null ? catalog.MidHail : null;
	public Sprite BigHail => catalog != null ? catalog.BigHail : null;
	public Sprite Wind => catalog != null ? catalog.Wind : null;

	public Sprite RainCool => catalog != null ? catalog.RainCool : null;
	public Sprite SunTypeIncrease => catalog != null ? catalog.SunTypeIncrease : null;
	public Sprite MoonTypeIncrease => catalog != null ? catalog.MoonTypeIncrease : null;
	public Sprite ZombieHotRestless => catalog != null ? catalog.ZombieHotRestless : null;
	public Sprite PlantButter => catalog != null ? catalog.PlantButter : null;
	public List<Sprite> SeaweedSprites => catalog != null && catalog.SeaweedSprites != null ? catalog.SeaweedSprites : EmptySprites;

	private void Awake()
	{
		Instance = this;

		if (catalog == null)
			Debug.LogError("NormalSprite: falta asignar NormalSpriteCatalog.", this);
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}
}
