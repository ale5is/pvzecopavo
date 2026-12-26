/// <summary>
/// Read-only spectator state consumed by world-spawn presentation.
/// </summary>
public interface ISkySpectatorState
{
    bool LocalIsSpectator { get; }
}
