using UnityEngine;
using UnityEngine.UI;

public partial class SetPanel
{

    private void PlayButtonSound()
    {
        if (AudioManager.Instance == null ||
            GameManager.Instance == null ||
            GameManager.Instance.AudioConf == null ||
            GameManager.Instance.AudioConf.ButtonClick == null)
            return;

        AudioManager.Instance.PlayEFAudio(
            GameManager.Instance.AudioConf.ButtonClick,
            transform.position,
            true
        );
    }

    private void SetActive(GameObject obj, bool value)
    {
        if (obj != null)
            obj.SetActive(value);
    }

    private void SetActive(Image image, bool value)
    {
        if (image != null)
            image.gameObject.SetActive(value);
    }

    private void SetCheck(Image image, bool value)
    {
        if (image == null || NormalSprite.Instance == null)
            return;

        image.sprite = value
            ? NormalSprite.Instance.CheckBoxYes
            : NormalSprite.Instance.CheckBox;
    }

    public void VolumeChange()
    {
        if (AudioManager.Instance == null ||
            SoundSlider == null ||
            MusicSlider == null)
            return;

        AudioManager.Instance.SetVolume(
            SoundSlider.value,
            MusicSlider.value
        );
    }
}
