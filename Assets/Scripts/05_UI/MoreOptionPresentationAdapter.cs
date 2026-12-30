using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Owns only the serialized bindings of the existing MoreOption subtree.
/// This component is intended for MoreOption root GO 653, which starts inactive.
/// It deliberately has no Awake/OnEnable registration or cached initialization:
/// SetPanel resolves it synchronously while including inactive descendants.
/// </summary>
public sealed class MoreOptionPresentationAdapter : MonoBehaviour, IMoreOptionPresentation
{
    [Header("Pages")]
    [SerializeField] private GameObject AllMoreOptionPage;
    [SerializeField] private GameObject GrapNoAndroid;
    [SerializeField] private GameObject MOMainPage;
    [SerializeField] private GameObject MOHardPage;
    [SerializeField] private GameObject MOGraphicsPage;
    [SerializeField] private GameObject MOQuickChatPage;
    [SerializeField] private GameObject MOStatisticsPage;

    [Header("Option indicators")]
    [SerializeField] private Image CardSlectorBt;
    [SerializeField] private Image CdDownBt;
    [SerializeField] private Image LightningBt;
    [SerializeField] private Image NormalSunBt;
    [SerializeField] private Image OpenQChatBt;
    [SerializeField] private Image RainFogBt;
    [SerializeField] private Image SlowSunBt;
    [SerializeField] private Image SunUpBt;
    [SerializeField] private Image VsyncBt;
    [SerializeField] private Image FrameDisplayBt;

    [Header("Display labels")]
    [SerializeField] private Text FrameText;
    [SerializeField] private Text ResolutionText;

    [Header("Quick chat inputs")]
    [SerializeField] private InputField QuickChat1;
    [SerializeField] private InputField QuickChat2;
    [SerializeField] private InputField QuickChat3;

    GameObject IMoreOptionPresentation.AllMoreOptionPage => AllMoreOptionPage;
    GameObject IMoreOptionPresentation.GrapNoAndroid => GrapNoAndroid;
    GameObject IMoreOptionPresentation.MOMainPage => MOMainPage;
    GameObject IMoreOptionPresentation.MOHardPage => MOHardPage;
    GameObject IMoreOptionPresentation.MOGraphicsPage => MOGraphicsPage;
    GameObject IMoreOptionPresentation.MOQuickChatPage => MOQuickChatPage;
    GameObject IMoreOptionPresentation.MOStatisticsPage => MOStatisticsPage;

    Image IMoreOptionPresentation.CardSlectorBt => CardSlectorBt;
    Image IMoreOptionPresentation.CdDownBt => CdDownBt;
    Image IMoreOptionPresentation.LightningBt => LightningBt;
    Image IMoreOptionPresentation.NormalSunBt => NormalSunBt;
    Image IMoreOptionPresentation.OpenQChatBt => OpenQChatBt;
    Image IMoreOptionPresentation.RainFogBt => RainFogBt;
    Image IMoreOptionPresentation.SlowSunBt => SlowSunBt;
    Image IMoreOptionPresentation.SunUpBt => SunUpBt;
    Image IMoreOptionPresentation.VsyncBt => VsyncBt;
    Image IMoreOptionPresentation.FrameDisplayBt => FrameDisplayBt;

    Text IMoreOptionPresentation.FrameText => FrameText;
    Text IMoreOptionPresentation.ResolutionText => ResolutionText;

    InputField IMoreOptionPresentation.QuickChat1 => QuickChat1;
    InputField IMoreOptionPresentation.QuickChat2 => QuickChat2;
    InputField IMoreOptionPresentation.QuickChat3 => QuickChat3;
}
