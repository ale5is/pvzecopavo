using System.Collections;
using System.Collections.Generic;
using SaveClass;
using SocketSave;
using UnityEngine;

public abstract class MapBase : MonoBehaviour
{
    public Fog fog;

    public SpriteRenderer ChangeSprite;

    public Sprite Day;

    public Sprite Sunset;

    public Sprite Night;

    public Sprite GotoSprite;

    public int GraveStoneNum;

    public int GraveStoneLine;

    public Color puddleColor = new Color(1f, 1f, 1f);

    public List<GameObject> MapLights = new List<GameObject>();

    protected List<LawnMower> mowers = new List<LawnMower>();

    protected List<int> SpawnZombieLine = new List<int>();

    private List<GridSelector> gridSelectors = new List<GridSelector>();

    private float currTempt;

    [SerializeField]
    private float targetTempt;

    private float manmadeTempt;

    private float natureTempt;

    [SerializeField]
    private float fadeTempt;

    [SerializeField]
    private float entityTempt;

    protected List<CustomTile> tiles = new List<CustomTile>();

    [Header("Prefabs")]
    [SerializeField] private GridSelector gridSelectorPrefab;

    // =========================================================
    // PROPIEDADES DEL MAPA
    // =========================================================

    public abstract Vector2Int MapGridNum { get; }

    public abstract Vector2 MapHalfLengthWidth { get; }

    public abstract List<Grid> GridList { get; }

    public virtual float EndLine { get; } = -7.6f;

    public virtual bool IsWaterShow { get; }

    public virtual bool IsFacingLeft { get; }

    public virtual Color32 SplashColor { get; } = Color.white;

    protected virtual int mapTempt { get; } = 10;

    protected virtual List<int> SpawnLimitLine { get; }

    // =========================================================
    // TEMPERATURA
    // =========================================================

    public float CurrTempt
    {
        get
        {
            return currTempt;
        }
        private set
        {
            currTempt = Mathf.Clamp(value, -50f, 50f);

            MapFocusRegistry.NotifyTemperatureChanged(this);
        }
    }

    public float FadeTempt
    {
        get
        {
            return fadeTempt;
        }
        set
        {
            if (fadeTempt == value)
            {
                return;
            }

            fadeTempt = Mathf.Clamp(value, -30f, 30f);

            if (Mathf.Abs(fadeTempt) < 0.2f)
            {
                fadeTempt = 0f;
            }

            RefreshManmadeTemperature();
        }
    }

    public float EntityTempt
    {
        get
        {
            return entityTempt;
        }
        set
        {
            if (entityTempt == value)
            {
                return;
            }

            entityTempt = Mathf.Clamp(value, -30f, 30f);

            RefreshManmadeTemperature();
        }
    }

    // =========================================================
    // INICIALIZACION
    // =========================================================

    public void BaseInitMap()
    {
        InitMap();
        RefreshNatureTemperature();
        RefreshManmadeTemperature();

        CurrTempt = targetTempt;

        StartCoroutine(GoTargetTempt());
    }

    public void BaseTimeChange(int time)
    {
        TimeChange(time);
        RefreshNatureTemperature();
    }

    protected abstract void InitMap();

    public abstract void TimeInitMap(int time);

    protected abstract void TimeChange(int time);

    public virtual void ZombieDeadEvent(ZombieBase zombie)
    {
    }

    public virtual void SpawnMower()
    {
    }

    // =========================================================
    // ZOMBIES
    // =========================================================

    public virtual List<Vector2> GetShowZombiePos(int PosNum)
    {
        return MapZombiePreviewPositionPolicy.GetPositions(transform.position, PosNum);
    }

    // =========================================================
    // LUCES
    // =========================================================

    public void LightOpenClose()
    {
        IGlobalLightContext globalLightContext = GlobalLightContextRegistry.Current;
        if (MapLights == null || MapLights.Count == 0 || globalLightContext == null || !globalLightContext.HasLight)
        {
            return;
        }
        MapLightPresenter.UpdateLights(MapLights, globalLightContext, GetIsDay());
    }

    public bool GetIsDay()
    {
        // The removed serialized SkyManager reference was null on every map prefab.
        // Preserve the resulting legacy behavior; this does not restore day/night.
        return false;
    }

    // =========================================================
    // SINCRONIZACION
    // =========================================================

    public void SynMap(SynMap Syn)
    {
        if (Syn == null || Syn.SynCode == null || Syn.SynCode.Length < 2)
            return;

        if (Syn.SynCode[0] == 1)
        {
            int mowerIndex = Syn.SynCode[1];
            if (mowers != null &&
                mowerIndex >= 0 &&
                mowerIndex < mowers.Count &&
                mowers[mowerIndex] != null)
            {
                mowers[mowerIndex].Launch(synClient: true);
            }
        }

        OwnerSynMap(Syn);
    }

    public virtual void SpawnAllGraveStone()
    {
    }

    public virtual void SnowInit()
    {
    }

    public virtual void WindScaleReset()
    {
    }

    public virtual void WindDirectionReset()
    {
    }

    public virtual void MapCloudClear(MapCloud cloud)
    {
    }

    protected virtual void OwnerSynMap(SynMap Syn)
    {
    }

    public virtual bool SpSpawnZombie(
        out Vector2 pos,
        out int SPCode)
    {
        pos = default;
        SPCode = 0;
        return false;
    }

    // =========================================================
    // LINEA ALEATORIA DE SPAWN
    // =========================================================

    public int GetRandomLine(int spCode)
    {
        return MapSpawnLinePolicy.GetRandomLine(
            MapGridNum.y,
            spCode,
            ref SpawnZombieLine,
            SpawnLimitLine);
    }

    public virtual void SetStripe(int lineX)
    {
    }

    // =========================================================
    // TEMPERATURA AUTOMATICA
    // =========================================================

    private IEnumerator GoTargetTempt()
    {
        WaitForSeconds wait = new WaitForSeconds(1f);

        while (true)
        {
            yield return wait;

            float nextTemperature = MapTemperaturePolicy.MoveTowardsTarget(CurrTempt, targetTempt);
            if (nextTemperature != CurrTempt)
                CurrTempt = nextTemperature;

            if (FadeTempt != 0f)
                FadeTempt = MapTemperaturePolicy.AdvanceFade(CurrTempt, FadeTempt);
        }
    }

    public void RefreshManmadeTemperature()
    {
        MapTemperaturePolicy.Targets targets = MapTemperaturePolicy.CalculateTargets(
            FadeTempt,
            EntityTempt,
            natureTempt);
        manmadeTempt = targets.Manmade;
        targetTempt = targets.Target;
    }

    public void RefreshNatureTemperature()
    {
        // The removed serialized SkyManager/LV references were null on every map
        // prefab, so the former implementation always returned before any writes.
    }

    // =========================================================
    // CONDICION DE SOL
    // =========================================================

    protected bool SkySunCondition()
    {
        // All four removed serialized manager references were null on every map
        // prefab; preserve the former branch result (true) without activating
        // infinite-sun or LastStand suppression.
        return true;
    }

    // =========================================================
    // GRID SELECTORS
    // =========================================================

    public void DisplayGridSelector()
    {
        gridSelectors = MapGridSelectorPresenter.Display(
            transform,
            gridSelectorPrefab,
            GridList,
            gridSelectors);
    }

    public void HideGridSelector()
    {
        MapGridSelectorPresenter.Hide(gridSelectors);
    }

    public List<GridSelector> GetGridSelector()
    {
        gridSelectors = MapGridSelectorPresenter.GetValidSelectors(gridSelectors);
        return gridSelectors;
    }

    // =========================================================
    // CUSTOM MAP
    // =========================================================

    public virtual void CustomMapEditInit(
        int vertical,
        int horizontal,
        CustomMapSave save)
    {
    }

    public List<CustomTile> GetAroundTile(Vector2Int point)
    {
        return CustomMapTileQueryService.GetAroundTile(tiles, point);
    }

    public virtual int ChangeDecoration(int decorType)
    {
        return 0;
    }
}
