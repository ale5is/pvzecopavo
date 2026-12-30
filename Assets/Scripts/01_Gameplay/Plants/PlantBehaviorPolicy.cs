/// <summary>Pure gameplay predicates and integer rules shared by plant variants.</summary>
public static class PlantBehaviorPolicy
{
    public static bool CanProduce(
        bool isSleeping,
        bool isIceTrap,
        bool gameIsStarted,
        bool isIZombie,
        bool bootyIsAppeared,
        bool lastStandNoCooldown)
    {
        return !isSleeping &&
            !isIceTrap &&
            gameIsStarted &&
            !isIZombie &&
            !bootyIsAppeared &&
            !lastStandNoCooldown;
    }

    public static bool ShouldBlockAttack(
        bool isSleeping,
        bool isIceTrap,
        bool hasGrid,
        bool gameIsStarted)
    {
        return isSleeping || isIceTrap || !hasGrid || !gameIsStarted;
    }

    public static int GetBulletSortOrder(int sortingOrder, int line, int bulletSort)
    {
        return (sortingOrder / 200 + line) * 200 + bulletSort;
    }

    public static int GetAttackValue(int attackValue, float customAttack)
    {
        return (int)((float)attackValue * customAttack);
    }
}
