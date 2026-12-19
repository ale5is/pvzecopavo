using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class LogPanelPresentationAdapter : MonoBehaviour, ILogPanelView
{
    [SerializeField] private Text logText;
    [SerializeField] private Text buttonText;
    [SerializeField] private Button button;

    public Text LogText => logText;
    public Text ButtonText => buttonText;
    public Button Button => button;
}
