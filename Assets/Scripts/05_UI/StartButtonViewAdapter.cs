using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class StartButtonViewAdapter : MonoBehaviour, IStartButtonView
{
    [SerializeField] private Text startText;

    private Image lightImage;

    public Text StartText
    {
        get => startText;
        set => startText = value;
    }

    public Image LightImage
    {
        get
        {
            if (lightImage == null)
            {
                Transform light = transform.Find("Light");
                lightImage = light != null ? light.GetComponent<Image>() : null;
            }

            return lightImage;
        }
    }
}
