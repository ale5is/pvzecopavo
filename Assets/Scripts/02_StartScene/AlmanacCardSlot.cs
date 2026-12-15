using UnityEngine;

namespace StartScene
{
	public class AlmanacCardSlot : MonoBehaviour
	{
		public PlantType plantType;

		public ZombieType zombieType;

		public SpriteRenderer REnderer;

		public TextMesh NeedNumText;

		private Sprite NomalSprite;

		private float CdTime;

		private void Start()
		{
			if (REnderer != null)
				NomalSprite = REnderer.sprite;
		}

		public void UpdateInfo(UIPlantCardNC nC)
		{
			if (nC == null || REnderer == null || NeedNumText == null)
			{
				ResetInfo();
				return;
			}

			plantType = nC.CardPlantType;
			zombieType = nC.CardZombieType;
			if (nC.CardPlantType != PlantType.Nope || nC.CardZombieType != ZombieType.Nope)
			{
				REnderer.sprite = nC.OwnerSprite;
				NeedNumText.text = nC.NeedNum.ToString();
				CdTime = nC.CDTime;
			}
			else
			{
				REnderer.sprite = NomalSprite;
				NeedNumText.text = "";
				CdTime = 0f;
			}
			if (nC.CardPlantType != PlantType.MoonTombStone &&
				nC.CardPlantType != PlantType.Nope &&
				(GameManager.Instance == null ||
				 GameManager.Instance.LocalPlayerSave == null ||
				 GameManager.Instance.LocalPlayerSave.UnlockedPlants == null ||
				 !GameManager.Instance.LocalPlayerSave.UnlockedPlants.Contains(nC.CardPlantType)))
			{
				plantType = PlantType.Nope;
				REnderer.sprite = NomalSprite;
				NeedNumText.text = "";
				CdTime = 0f;
			}
		}

		public void ResetInfo()
		{
			plantType = PlantType.Nope;
			zombieType = ZombieType.Nope;
			if (REnderer != null)
				REnderer.sprite = NomalSprite;
			if (NeedNumText != null)
				NeedNumText.text = "";
			CdTime = 0f;
		}

		private void OnMouseEnter()
		{
			if (!MyTool.IsPointerOverGameObject() &&
				REnderer != null &&
				(plantType != PlantType.Nope || zombieType != ZombieType.Nope))
			{
				REnderer.material.SetFloat("_Brightness", 1.3f);
			}
		}

		private void OnMouseExit()
		{
			if (REnderer != null)
				REnderer.material.SetFloat("_Brightness", 1f);
		}

		private void OnMouseDown()
		{
			if ((plantType == PlantType.Nope && zombieType == ZombieType.Nope) ||
				MyTool.IsPointerOverGameObject())
			{
				return;
			}

			if (AudioManager.Instance != null &&
				GameManager.Instance != null &&
				GameManager.Instance.AudioConf != null)
			{
				AudioClip clip = Random.Range(0, 2) == 1
					? GameManager.Instance.AudioConf.Tap
					: GameManager.Instance.AudioConf.Tap2;
				if (clip != null)
					AudioManager.Instance.PlayEFAudio(clip, transform.position, isAll: true);
			}

			LoadThis();
		}

		public void LoadThis()
		{
			if (AlmcPlantLoader.Instance == null)
				return;

			string cost = NeedNumText != null ? NeedNumText.text : string.Empty;
			AlmcPlantLoader.Instance.LoadPlant(plantType, zombieType, cost, CdTime);
		}
	}
}
