using System.Collections.Generic;
using UnityEngine;

public interface IMultiplayerScenePresentation
{
    List<Animator> ShovelAnims { get; }
    List<Animator> HammerAnims { get; }
    Animator GridSelector { get; }
    TextMesh GridSelectorName { get; }
}
