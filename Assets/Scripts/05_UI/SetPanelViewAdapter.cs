using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Owns the original serialized view references for the SetPanel controller.
/// </summary>
public sealed class SetPanelViewAdapter : MonoBehaviour, ISetPanelView
{
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider soundSlider;
    [SerializeField] private Text continueText;
    [SerializeField] private Text continueText2;
    [SerializeField] private GameObject backMenu;
    [SerializeField] private GameObject restart;
    [SerializeField] private GameObject clientQuit;
    [SerializeField] private GameObject moreOption;
    [SerializeField] private GameObject frameDisObj;
    [SerializeField] private Image fullScreen;
    [SerializeField] private Image x2Speed;

    Slider ISetPanelView.MusicSlider => musicSlider;
    Slider ISetPanelView.SoundSlider => soundSlider;
    Text ISetPanelView.ContinueText => continueText;
    Text ISetPanelView.ContinueText2 => continueText2;
    GameObject ISetPanelView.BackMenu => backMenu;
    GameObject ISetPanelView.Restart => restart;
    GameObject ISetPanelView.ClientQuit => clientQuit;
    GameObject ISetPanelView.MoreOption => moreOption;
    GameObject ISetPanelView.FrameDisObj => frameDisObj;
    Image ISetPanelView.FullScreen => fullScreen;
    Image ISetPanelView.X2Speed => x2Speed;
}
