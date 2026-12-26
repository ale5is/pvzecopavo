using UnityEngine;

/// <summary>
/// Visual surface for a chooser card; gameplay state remains on UIPlantCardNC.
/// </summary>
public interface IUIPlantCardNCView
{
    bool HasCardImage { get; }
    bool HasNeedText { get; }
    void ResolveTargets();
    Sprite CaptureOwnerSprite();
    void SetCardColor(Color color);
    void SetCardSprite(Sprite sprite);
    void SetNeedText(string text);
}
