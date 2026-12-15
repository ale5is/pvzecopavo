using System.Collections.Generic;
using UnityEngine;

public class CustomTile : MonoBehaviour
{
    public SpriteRenderer UpBorder;
    public SpriteRenderer DownBorder;
    public SpriteRenderer LeftBorder;
    public SpriteRenderer RightBorder;
    public List<Sprite> GridSprites = new List<Sprite>();
    public List<Sprite> StoneGridSprites = new List<Sprite>();
    public SpriteMask WaterMask;
    public Grid CurrGrid;

    private TileType Type;
    private List<CustomTile> AroundTiles;
    private SpriteRenderer tileRenderer;

    private void Awake()
    {
        tileRenderer = GetComponent<SpriteRenderer>();
    }

    private Sprite GetSprite(List<Sprite> sprites, int index)
    {
        if (sprites == null || index < 0 || index >= sprites.Count)
            return null;
        return sprites[index];
    }

    public void SetType(TileType type, Grid grid)
    {
        if (grid == null)
        {
            Debug.LogWarning("[CustomTile] Ignored tile setup without a grid.");
            return;
        }

        if ((int)type < (int)TileType.Nope ||
            (int)type > (int)TileType.Stone)
        {
            Debug.LogWarning("[CustomTile] Invalid saved tile type; using grass.");
            type = TileType.Grass;
        }

        if (tileRenderer == null)
            tileRenderer = GetComponent<SpriteRenderer>();

        Type = type;
        CurrGrid = grid;
        grid.customTile = this;

        MapBase map = MapManager.Instance != null
            ? MapManager.Instance.GetCurrMap(grid.Position)
            : null;
        AroundTiles = map != null
            ? map.GetAroundTile(grid.Point)
            : new List<CustomTile>();

        RefreshState();
        if (AroundTiles != null)
        {
            for (int i = 0; i < AroundTiles.Count; i++)
            {
                if (AroundTiles[i] != null && AroundTiles[i] != this)
                    AroundTiles[i].RefreshState();
            }
        }

        grid.isEmpty = type == TileType.Nope;
        grid.isWaterGrid = type == TileType.Water;
        grid.isHardGrid = type == TileType.Stone;

        if (WaterMask != null)
            WaterMask.enabled = type == TileType.Water;

        if (UpBorder != null) UpBorder.sortingOrder = type == TileType.Grass ? 3 : 5;
        if (DownBorder != null) DownBorder.sortingOrder = type == TileType.Grass ? 3 : 5;
        if (LeftBorder != null) LeftBorder.sortingOrder = type == TileType.Grass ? 4 : 6;
        if (RightBorder != null) RightBorder.sortingOrder = type == TileType.Grass ? 4 : 6;

        switch (type)
        {
            case TileType.Nope:
                SetBorderSprites(null, null, null, null);
                if (tileRenderer != null) tileRenderer.sprite = null;
                break;

            case TileType.Grass:
                bool even = (grid.Point.x + grid.Point.y) % 2 == 0;
                SetBorderSprites(
                    GetSprite(GridSprites, even ? 1 : 6),
                    GetSprite(GridSprites, even ? 2 : 7),
                    GetSprite(GridSprites, even ? 3 : 8),
                    GetSprite(GridSprites, even ? 4 : 9));
                if (tileRenderer != null)
                    tileRenderer.sprite = GetSprite(GridSprites, even ? 0 : 5);
                break;

            case TileType.Water:
                SetBorderSprites(
                    GetSprite(GridSprites, 11),
                    GetSprite(GridSprites, 12),
                    GetSprite(GridSprites, 13),
                    GetSprite(GridSprites, 14));
                if (tileRenderer != null)
                    tileRenderer.sprite = GetSprite(GridSprites, 10);
                break;

            case TileType.Stone:
                SetBorderSprites(null, null, null, null);
                if (tileRenderer != null)
                    tileRenderer.sprite = GetSprite(StoneGridSprites,
                        (grid.Point.x + grid.Point.y) % 2 == 0 ? 0 : 1);
                break;
        }
    }

    private void SetBorderSprites(Sprite up, Sprite down, Sprite left, Sprite right)
    {
        if (UpBorder != null) UpBorder.sprite = up;
        if (DownBorder != null) DownBorder.sprite = down;
        if (LeftBorder != null) LeftBorder.sprite = left;
        if (RightBorder != null) RightBorder.sprite = right;
    }

    public void RefreshState()
    {
        if (CurrGrid == null)
            return;

        if (AroundTiles == null || AroundTiles.Count < 8)
        {
            MapBase map = MapManager.Instance != null
                ? MapManager.Instance.GetCurrMap(CurrGrid.Position)
                : null;
            AroundTiles = map != null
                ? map.GetAroundTile(CurrGrid.Point)
                : new List<CustomTile>();
        }

        if (AroundTiles == null)
            return;

        for (int i = 0; i < AroundTiles.Count; i++)
        {
            CustomTile neighbor = AroundTiles[i];
            if (neighbor == null || neighbor.CurrGrid == null)
                continue;

            SpriteRenderer border = null;
            Vector2Int point = neighbor.CurrGrid.Point;
            if (point == CurrGrid.Point + new Vector2Int(0, -1)) border = UpBorder;
            else if (point == CurrGrid.Point + new Vector2Int(0, 1)) border = DownBorder;
            else if (point == CurrGrid.Point + new Vector2Int(-1, 0)) border = LeftBorder;
            else if (point == CurrGrid.Point + new Vector2Int(1, 0)) border = RightBorder;

            if (border == null) continue;

            bool hideBorder =
                (neighbor.Type == TileType.Water && Type == TileType.Grass) ||
                (neighbor.Type == TileType.Stone && Type == TileType.Grass) ||
                neighbor.Type == Type;
            border.enabled = !hideBorder;
        }
    }

    public void SetColor(Color color)
    {
        if (UpBorder != null) UpBorder.color = color;
        if (DownBorder != null) DownBorder.color = color;
        if (LeftBorder != null) LeftBorder.color = color;
        if (RightBorder != null) RightBorder.color = color;
        if (tileRenderer == null) tileRenderer = GetComponent<SpriteRenderer>();
        if (tileRenderer != null) tileRenderer.color = color;
    }

    public TileType GetTileType()
    {
        return Type;
    }
}