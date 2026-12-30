using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class SeedCChangePageViewAdapter : MonoBehaviour, ISeedCChangePageView
{
    private Image lightImage;

    public Image LightImage
    {
        get
        {
            if (lightImage == null)
            {
                Transform light = transform.Find("Light");
                if (light == null)
                    throw new MissingComponentException("SeedCChangePage requires a direct child named Light.");

                lightImage = light.GetComponent<Image>();
                if (lightImage == null)
                    throw new MissingComponentException("SeedCChangePage Light child requires an Image component.");
            }

            return lightImage;
        }
    }

    public void SetLightVisible(bool visible)
    {
        LightImage.transform.localScale = visible ? Vector3.one : Vector3.zero;
    }
}
