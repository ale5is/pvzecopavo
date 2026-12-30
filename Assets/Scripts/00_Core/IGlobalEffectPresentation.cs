/// <summary>
/// Port used by the weather system to refresh the global-effect presentation.
/// </summary>
public interface IGlobalEffectPresentation
{
    void RefreshEffect(IWeatherStateProvider weatherState);
}
