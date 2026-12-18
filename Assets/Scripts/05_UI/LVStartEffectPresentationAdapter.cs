using UnityEngine;

/// <summary>
/// Owns the original LVStartEF component binding on the persistent Canvas root.
/// </summary>
public sealed class LVStartEffectPresentationAdapter : MonoBehaviour, ILVStartEffectPresentation
{
    [SerializeField] private LVStartEF lvStartEf;

    public LVStartEF BoundLVStartEffect => lvStartEf;

    private void OnEnable()
    {
        if (lvStartEf == null)
        {
            Debug.LogError("[LVStartEffectPresentationAdapter] LVStartEF binding is missing.", this);
            return;
        }

        if (!LVStartEffectPresentationRegistry.Register(this))
            Debug.LogError("[LVStartEffectPresentationAdapter] Another LVStartEF presenter is already registered.", this);
    }

    private void OnDisable()
    {
        LVStartEffectPresentationRegistry.Unregister(this);
    }

    public void ShowStart()
    {
        if (lvStartEf != null)
            lvStartEf.Show();
    }

    public void Stop()
    {
        if (lvStartEf != null)
            lvStartEf.StopAll();
    }

    public void ShowBigWave()
    {
        if (lvStartEf != null)
            lvStartEf.ShowBigWave();
    }

    public void ShowFinalWave()
    {
        if (lvStartEf != null)
            lvStartEf.ShowFinalWave();
    }
}
