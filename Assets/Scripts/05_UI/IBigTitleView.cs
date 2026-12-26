using UnityEngine.UI;

/// <summary>
/// Serialized text targets consumed by the BigTitle battle-title controller.
/// </summary>
public interface IBigTitleView
{
    Text TitleText { get; }
    Text BlackText { get; }
}
