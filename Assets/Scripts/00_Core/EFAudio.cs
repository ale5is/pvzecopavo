using UnityEngine;

public class EFAudio : MonoBehaviour
{
	private AudioSource audioSource;

	private bool isClosed;

	public string PlayClipName;

	public void Init(AudioClip clip, float Volume)
	{
		isClosed = false;
		PlayClipName = string.Empty;
		audioSource = GetComponent<AudioSource>();

		if (audioSource == null)
		{
			Debug.LogError("[EFAudio] The effect-audio prefab has no AudioSource; destroying the invalid instance.");
			isClosed = true;
			Destroy(base.gameObject);
			return;
		}

		if (clip == null)
		{
			Debug.LogWarning("[EFAudio] Cannot play a null clip.");
			Close();
			return;
		}

		audioSource.volume = Volume;
		PlayClipName = clip.name;
		audioSource.PlayOneShot(clip);
	}

	public void Close()
	{
		if (isClosed)
			return;

		isClosed = true;
		if (AudioManager.Instance != null && !string.IsNullOrEmpty(PlayClipName))
			AudioManager.Instance.RemoveEFAudio(this, PlayClipName);

		GameObject prefab =
			GameManager.Instance != null &&
			GameManager.Instance.AudioConf != null
				? GameManager.Instance.AudioConf.EFAudio
				: null;

		if (prefab != null)
			PoolManager.Instance.PushObj(prefab, base.gameObject);
		else
			Destroy(base.gameObject);
	}

	private void Update()
	{
		if (audioSource == null || !audioSource.isPlaying)
			Close();
	}
}
