using UnityEngine.UI;

public interface ILogPanelView
{
    Text LogText { get; }
    Text ButtonText { get; }
    Button Button { get; }
}
