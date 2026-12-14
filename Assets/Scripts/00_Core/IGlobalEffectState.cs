/// <summary>
/// Read-only query contract for active global gameplay effects.
/// </summary>
public interface IGlobalEffectState
{
    bool IsHaveThisEff(GobalEffect effect);
}
