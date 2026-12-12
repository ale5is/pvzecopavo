using UnityEngine;

public class EFAudio : MonoBehaviour
{
	private AudioSource audioSource;

	private bool isClosed;

	public string PlayClipName;

	public bool Init(AudioClip clip, float Volume)
	{
		isClosed = false;
		PlayClipName = string.Empty;
		audioSource = GetComponent<AudioSource>();

		if (audioSource == null || clip == null)
		{
			Debug.LogError("[EFAudio] Cannot initialize an effect instance without an AudioSource and clip.");
			isClosed = true;
			Destroy(base.gameObject);
			return false;
		}

		audioSource.volume = Volume;
		PlayClipName = clip.name;
		audioSource.PlayOneShot(clip);
		return true;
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

		if (prefab != null && PoolManager.Instance != null)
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
