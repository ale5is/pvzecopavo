using System.Collections.Generic;
using SocketSave;
using UnityEngine;

public partial class BattlePlayerList : MonoBehaviour
{

    private void UpdateAllMapSprites()
    {
        if (MapManager.Instance == null ||
            MapManager.Instance.mapList == null ||
            MapManager.Instance.mapList.Count == 0)
        {
            return;
        }

        MapBase map = MapManager.Instance.mapList[0];

        if (map == null)
            return;

        Sprite sprite = map.GotoSprite;

        UpdateMapSprite(HostShow, sprite);
        UpdateMapSprite(Player2Show, sprite);
        UpdateMapSprite(Player3Show, sprite);
        UpdateMapSprite(Player4Show, sprite);
    }

    private void UpdateMapSprite(
        PlayerShow show,
        Sprite sprite)
    {
        if (show == null ||
            show.MapSprite == null ||
            !show.gameObject.activeSelf)
        {
            return;
        }

        show.MapSprite.sprite = sprite;
    }

    public void UpdateMapSprite(
        string playerName,
        Vector2 pos)
    {
        if (MapManager.Instance == null)
            return;

        MapBase map =
            MapManager.Instance.GetCurrMap(pos);

        if (map == null)
            return;

        PlayerShow show =
            GetPlayerShow(playerName);

        if (show != null &&
            show.MapSprite != null)
        {
            show.MapSprite.sprite =
                map.GotoSprite;
        }
    }

    public void PreviewPlant(PlantPreview apply)
    {
        if (!CanPreview(apply))
            return;

        PlayerShow show = GetPlayerShow(apply.PlayerName);

        if (show == null)
            return;

        if (apply.plantType == PlantType.Nope)
        {
            ClearPlantPreview(show);
            return;
        }

        if (MapManager.Instance == null)
            return;

        Grid grid =
            MapManager.Instance.GetGridByWorldPos(
                apply.GridPos
            );

        if (grid == null)
            return;

        ShowGridSelector(show, grid);

        if (show.plantInGrid == null)
        {
            if (PlantManager.Instance == null)
                return;

            show.plantInGrid =
                PlantManager.Instance.GetNewPlant(
                    apply.plantType
                );

            if (show.plantInGrid == null)
                return;

            show.plantInGrid.transform.SetParent(
				PlantManager.Instance.RuntimeObjectsRoot
            );

            show.plantInGrid.InitForCreate(
                true,
                grid,
                apply.isImtor
            );
        }
        else
        {
            show.plantInGrid.UpdateForCreate(grid);
        }
    }

    public void PreviewZombie(ZombiePreview apply)
    {
        if (!CanPreview(apply))
            return;

        PlayerShow show = GetPlayerShow(apply.PlayerName);

        if (show == null)
            return;

        if (apply.zombieType == ZombieType.Nope)
        {
            ClearZombiePreview(show);
            return;
        }

        if (MapManager.Instance == null)
            return;

        Grid grid =
            MapManager.Instance.GetGridByWorldPos(
                apply.GridPos
            );

        if (grid == null)
            return;

        ShowGridSelector(show, grid);

        if (show.zombieInGrid == null)
        {
            if (ZombieManager.Instance == null ||
                PlantManager.Instance == null)
            {
                return;
            }

            show.zombieInGrid =
                ZombieManager.Instance.GetNewZombie(
                    apply.zombieType
                );

            if (show.zombieInGrid == null)
                return;

            show.zombieInGrid.transform.SetParent(
                PlantManager.Instance.RuntimeObjectsRoot
            );

            show.zombieInGrid.CreateInit(
                true,
                grid,
                apply.isRat
            );
        }
        else
        {
            show.zombieInGrid.UpdateForCreate(grid);
        }
    }

    private bool CanPreview(PlantPreview apply)
    {
        if (apply == null ||
            GameManager.Instance == null ||
            GameManager.Instance.LocalPlayerSave == null ||
            LV.Instance == null)
        {
            return false;
        }

        string localName =
            GameManager.Instance.LocalPlayerSave.playerName;

        if (apply.PlayerName == localName)
            return false;

        return LV.Instance.CurrLVType != LVType.PvP ||
               PvPSelector.Instance == null ||
               PvPSelector.Instance.IsSameTeam(
                   apply.PlayerName
               );
    }

    private bool CanPreview(ZombiePreview apply)
    {
        if (apply == null ||
            GameManager.Instance == null ||
            GameManager.Instance.LocalPlayerSave == null ||
            LV.Instance == null)
        {
            return false;
        }

        string localName =
            GameManager.Instance.LocalPlayerSave.playerName;

        if (apply.PlayerName == localName)
            return false;

        return LV.Instance.CurrLVType != LVType.PvP ||
               PvPSelector.Instance == null ||
               PvPSelector.Instance.IsSameTeam(
                   apply.PlayerName
               );
    }

    private void ShowGridSelector(
        PlayerShow show,
        Grid grid)
    {
        if (show == null ||
            show.GridSeletor == null)
        {
            return;
        }

        show.GridSeletor.gameObject.SetActive(true);

        show.GridSeletor.transform.position =
            grid.Position +
            new Vector2(-0.5f, 0.3f);
    }

    private void ClearPlantPreview(PlayerShow show)
    {
        if (show.plantInGrid != null)
        {
            show.plantInGrid.Dead(
                false,
                0f,
                true,
                false
            );

            show.plantInGrid = null;
        }

        HideGridSelector(show);
    }

    private void ClearZombiePreview(PlayerShow show)
    {
        if (show.zombieInGrid != null)
        {
            show.zombieInGrid.DirectDead(
                false,
                0f,
                true
            );

            show.zombieInGrid = null;
        }

        HideGridSelector(show);
    }

    private void HideGridSelector(PlayerShow show)
    {
        if (show != null &&
            show.GridSeletor != null)
        {
            show.GridSeletor.gameObject.SetActive(false);
        }
    }

    public void PreviewShovel(
        string playerName,
        Vector2 pos,
        bool isShow)
    {
        if (!CanUsePlayerPreview(playerName))
            return;

        PlayerShow show = GetPlayerShow(playerName);

        if (show == null)
            return;

        if (!isShow)
        {
            HideGridSelector(show);
            return;
        }

        if (MapManager.Instance == null)
            return;

        Grid grid =
            MapManager.Instance.GetGridByWorldPos(pos);

        if (grid == null)
            return;

        ShowGridSelector(show, grid);
    }

    public void PlayShovelAnimation(
        Vector2 gridPos,
        int sound,
        string playerName)
    {
        if (!CanUsePlayerPreview(playerName) ||
            MapManager.Instance == null ||
            ShovelAnims.Count == 0)
        {
            return;
        }

        Grid grid =
            MapManager.Instance.GetGridByWorldPos(
                gridPos
            );

        if (grid == null)
            return;

        Animator anim =
            GetNextAnimator(
                ShovelAnims,
                ref ShovelAnimNum
            );

        if (anim == null)
            return;

        anim.transform.position =
            grid.Position +
            new Vector2(0.5f, 0.5f);

        anim.Play(
            "Shovel",
            0,
            0f
        );

        PlayShovelSound(
            anim.transform.position,
            sound
        );
    }

    private Animator GetNextAnimator(
        List<Animator> animators,
        ref int index)
    {
        if (animators == null ||
            animators.Count == 0)
        {
            return null;
        }

        index++;

        if (index >= animators.Count)
            index = 0;

        return animators[index];
    }

    private void PlayShovelSound(
        Vector3 position,
        int sound)
    {
        if (sound != 1 && sound != 2)
            return;

        if (AudioManager.Instance == null ||
            GameManager.Instance == null ||
            GameManager.Instance.AudioConf == null)
        {
            return;
        }

        bool first = Random.Range(0, 2) == 0;

        if (sound == 1)
        {
            AudioManager.Instance.PlayEFAudio(
                first
                    ? GameManager.Instance.AudioConf.Plant1
                    : GameManager.Instance.AudioConf.Plant2,
                position
            );
        }
        else
        {
            AudioManager.Instance.PlayEFAudio(
                first
                    ? GameManager.Instance.AudioConf.shoveling_snow1
                    : GameManager.Instance.AudioConf.shoveling_snow2,
                position
            );
        }
    }

    public void PlayHammerAnimation(
        Vector2 pos,
        int type,
        string playerName)
    {
        if (!CanUsePlayerPreview(playerName) ||
            MapManager.Instance == null ||
            HammerAnims.Count == 0)
        {
            return;
        }

        if (MapManager.Instance.GetGridByWorldPos(pos) == null)
            return;

        Animator anim =
            GetNextAnimator(
                HammerAnims,
                ref HammerAnimNum
            );

        if (anim == null)
            return;

        anim.transform.position =
            pos +
            new Vector2(0.24f, -0.45f);

        anim.Play(
            type == 1
                ? "anim_open_pot"
                : "anim_whack_zombie",
            0,
            0f
        );

        if (AudioManager.Instance != null &&
            GameManager.Instance != null &&
            GameManager.Instance.AudioConf != null)
        {
            AudioManager.Instance.PlayEFAudio(
                GameManager.Instance.AudioConf.swing,
                anim.transform.position
            );
        }
    }

    private void ClearPreview(PlayerShow show)
    {
        if (show == null)
            return;

        if (show.plantInGrid != null)
        {
            show.plantInGrid.Dead(
                false,
                0f,
                true,
                false
            );

            show.plantInGrid = null;
        }

        if (show.zombieInGrid != null)
        {
            show.zombieInGrid.DirectDead(
                false,
                0f,
                true
            );

            show.zombieInGrid = null;
        }

        HideGridSelector(show);
    }
}
