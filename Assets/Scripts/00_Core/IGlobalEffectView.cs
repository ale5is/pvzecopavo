using System.Collections.Generic;
using UnityEngine.UI;

/// <summary>
/// Image slots owned by the global-effect presentation view.
/// </summary>
public interface IGlobalEffectView
{
    IReadOnlyList<Image> EffImages { get; }
}
