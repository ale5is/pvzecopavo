using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Serialized view bindings for the existing MoreOption Canvas subtree.
/// SetPanel remains the controller and owns all option behavior.
/// </summary>
public interface IMoreOptionPresentation
{
    GameObject AllMoreOptionPage { get; }
    GameObject GrapNoAndroid { get; }
    GameObject MOMainPage { get; }
    GameObject MOHardPage { get; }
    GameObject MOGraphicsPage { get; }
    GameObject MOQuickChatPage { get; }
    GameObject MOStatisticsPage { get; }

    Image CardSlectorBt { get; }
    Image CdDownBt { get; }
    Image LightningBt { get; }
    Image NormalSunBt { get; }
    Image OpenQChatBt { get; }
    Image RainFogBt { get; }
    Image SlowSunBt { get; }
    Image SunUpBt { get; }
    Image VsyncBt { get; }
    Image FrameDisplayBt { get; }

    Text FrameText { get; }
    Text ResolutionText { get; }

    InputField QuickChat1 { get; }
    InputField QuickChat2 { get; }
    InputField QuickChat3 { get; }
}
