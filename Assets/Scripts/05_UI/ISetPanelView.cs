using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Scene-owned view references consumed by the SetPanel settings controller.
/// </summary>
public interface ISetPanelView
{
    Slider MusicSlider { get; }
    Slider SoundSlider { get; }
    Text ContinueText { get; }
    Text ContinueText2 { get; }
    GameObject BackMenu { get; }
    GameObject Restart { get; }
    GameObject ClientQuit { get; }
    GameObject MoreOption { get; }
    GameObject FrameDisObj { get; }
    Image FullScreen { get; }
    Image X2Speed { get; }
}
