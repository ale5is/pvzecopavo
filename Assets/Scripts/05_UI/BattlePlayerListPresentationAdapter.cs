using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BattlePlayerListPresentationAdapter : MonoBehaviour, IBattlePlayerRosterPresentation
{
    [SerializeField] private BattlePlayerList battlePlayerList;

    public BattlePlayerList BoundPlayerList => battlePlayerList;

    public bool LoadAllSeedBank(List<string> players, List<int> cardNumbers)
    {
        if (battlePlayerList == null)
        {
            Debug.LogError("BattlePlayerListPresentationAdapter: BattlePlayerList no está asignado.", this);
            return false;
        }

        GameObject playerListObject = battlePlayerList.gameObject;
        if (!playerListObject.activeSelf)
            playerListObject.SetActive(true);

        battlePlayerList.LoadAllSeedBank(players, cardNumbers);
        return true;
    }

    public void PlayShovelAnimation(Vector2 gridPos, int sound, string playerName)
    {
        if (battlePlayerList == null)
        {
            Debug.LogError("BattlePlayerListPresentationAdapter: BattlePlayerList no está asignado.", this);
            return;
        }

        battlePlayerList.PlayShovelAnimation(gridPos, sound, playerName);
    }
}
