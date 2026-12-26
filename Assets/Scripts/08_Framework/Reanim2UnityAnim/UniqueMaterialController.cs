using UnityEngine;

namespace Reanim2UnityAnim
{
	public class UniqueMaterialController : MonoBehaviour
	{
		public SpriteRenderer[] spriteRenderers;
		private Material[] runtimeMaterials;

		private void Awake()
		{
			if (spriteRenderers == null)
				return;

			runtimeMaterials = new Material[spriteRenderers.Length];
			for (int i = 0; i < spriteRenderers.Length; i++)
			{
				SpriteRenderer renderer = spriteRenderers[i];
				if (renderer == null || renderer.sharedMaterial == null)
					continue;

				Material instance = new Material(renderer.sharedMaterial);
				renderer.sharedMaterial = instance;
				runtimeMaterials[i] = instance;
			}
		}

		private void OnDestroy()
		{
			if (runtimeMaterials == null)
				return;

			for (int i = 0; i < runtimeMaterials.Length; i++)
			{
				Material instance = runtimeMaterials[i];
				if (instance == null)
					continue;

				if (Application.isPlaying)
					Destroy(instance);
				else
					DestroyImmediate(instance);
			}

			runtimeMaterials = null;
		}
	}
}
