/// <summary>
/// UI-owned card-cost lookup needed by the gameplay zombie placement service.
/// </summary>
public interface IZombiePlacementContext
{
    int? ResolveZombieCost(ZombieType zombieType);
}
