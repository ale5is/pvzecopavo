using UnityEngine;

/// <summary>
/// Owns the original LVStartEF component binding on the persistent Canvas root.
/// </summary>
public sealed class LVStartEffectPresentationAdapter : MonoBehaviour, ILVStartEffectPresentation
{
    [SerializeField] private LVStartEF lvStartEf;

    public LVStartEF BoundLVStartEffect => lvStartEf;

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
