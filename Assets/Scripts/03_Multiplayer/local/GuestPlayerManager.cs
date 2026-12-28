using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

[DisallowMultipleComponent]
public partial class GuestPlayerManager : MonoBehaviour
{
    [Serializable]
    public class Slot
    {
        [Tooltip("Nombre que se muestra sobre el cursor.")]
        public string playerName = "Jugador";

        [HideInInspector]
        public GuestDevice device = GuestDevice.None;

        [Header("Controles")]
        public GuestControlProfile controls =
            new GuestControlProfile();

        [Header("Visual")]
        public Color color = Color.white;

        public GameObject cursorVisual;

        public TextMesh cursorText;
    }

    public static GuestPlayerManager Instance;

    [NonSerialized] private IGuestPlayerSeedBankContext seedBankContext;

    [Header("Jugadores locales 1 a 4")]
    public List<Slot> slots = new List<Slot>
    {
        CreatePlayer1(),
        CreatePlayer2(),
        CreatePlayer3(),
        CreatePlayer4()
    };

    [Header("Cursor")]
    public GameObject defaultCursorVisual;

    public TextMesh defaultCursorText;

    [Range(0.2f, 1.5f)]
    public float cursorSizeFactor = 0.9f;

    public Vector2 cursorOffset =
        Vector2.zero;

    public bool tintTextWithPlayerColor =
        true;

    public bool showPlayerName =
        true;

    [Header("Recoleccion")]
    public bool guestCanCollect =
        true;

    [Range(0.05f, 1.5f)]
    public float collectRadius =
        0.55f;

    public bool includeTriggerColliders =
        true;

    public enum AutoJoinInput
    {
        Gamepad,
        WASD,
        Arrows
    }

    [Serializable]
    public class AutoJoinBinding
    {
        public AutoJoinInput input = AutoJoinInput.Gamepad;
        public KeyCode activateKey = KeyCode.None;
        public KeyCode deactivateKey = KeyCode.None;
        public bool enabled = true;
    }

    [Header("Asignacion automatica de Guest")]
    [Tooltip("Todos los Guest empiezan desactivados. El primer input que pulse su boton de activar toma el siguiente slot libre de Jugador 2 a 4.")]
    public bool autoAssignGuests = true;

    public AutoJoinBinding gamepadBinding = new AutoJoinBinding
    {
        input = AutoJoinInput.Gamepad,
        activateKey = KeyCode.None,
        deactivateKey = KeyCode.None,
        enabled = true
    };

    public AutoJoinBinding wasdBinding = new AutoJoinBinding
    {
        input = AutoJoinInput.WASD,
        activateKey = KeyCode.Z,
        deactivateKey = KeyCode.X,
        enabled = true
    };

    public AutoJoinBinding arrowsBinding = new AutoJoinBinding
    {
        input = AutoJoinInput.Arrows,
        activateKey = KeyCode.Return,
        deactivateKey = KeyCode.Backspace,
        enabled = true
    };

    private int assignedWasdSlot = -1;
    private int assignedArrowsSlot = -1;
    private readonly Dictionary<string, int> assignedGamepadSlots =
        new Dictionary<string, int>();

    [SerializeField]
    private bool autoJoinDefaultsApplied;

    [Header("General")]
    public bool dontDestroyOnLoad =
        true;

    public readonly List<GuestPlayer> Players =
        new List<GuestPlayer>();

    private readonly Dictionary<int, GuestPlayer> playersBySlot =
        new Dictionary<int, GuestPlayer>();

    private readonly Dictionary<int, GuestControlProfile> playerProfilesBySlot =
        new Dictionary<int, GuestControlProfile>();

    public event Action<
        GuestPlayer,
        PlantCard,
        Grid
    > ConfirmRequested;

    public static bool AllowPlayer1MouseInput
    {
        get
        {
            if (Instance == null)
                return true;

            return Instance.IsPlayer1MouseMode();
        }
    }

    private readonly List<PlantCard> cardBuffer =
        new List<PlantCard>();

    // Cartas que vienen de la cinta transportadora (niveles especiales).
    private readonly HashSet<PlantCard> beltCardSet =
        new HashSet<PlantCard>();

    [Header("Conveyor belt")]
    [SerializeField]
    private bool guestsUseConveyorBelt = true;

    // Una carta recien aparecida esta fuera de la mascara de la cinta (x local ~2.8);
    // solo se puede elegir cuando ya entro en la cinta.
    [SerializeField]
    private float beltMaxSelectableLocalX = 2.4f;

    private readonly Collider[] collectColliderBuffer =
        new Collider[64];

    private List<Grid> cellGridsRef;

    private int cellGridsCount;

    private float cellSize = 1.3f;





    private void Awake()
    {
        if (
            Instance != null &&
            Instance != this
        )
        {
            Debug.LogWarning(
                "[Guest] Ya hay un GuestPlayerManager en la escena; se elimina este duplicado."
            );

            Destroy(gameObject);

            return;
        }

        Instance = this;
        BindExistingSeedBankContext();

        EnsureFourSlots();

        if (!autoJoinDefaultsApplied)
        {
            slots[1].controls.enabled = false;
            slots[1].controls.mode = GuestControlMode.Disabled;
            slots[2].controls.enabled = false;
            slots[2].controls.mode = GuestControlMode.Disabled;
            slots[3].controls.enabled = false;
            slots[3].controls.mode = GuestControlMode.Disabled;
            slots[1].device = GuestDevice.None;
            slots[2].device = GuestDevice.None;
            slots[3].device = GuestDevice.None;
            autoJoinDefaultsApplied = true;
        }

        if (
            dontDestroyOnLoad &&
            transform.parent == null
        )
        {
            DontDestroyOnLoad(
                gameObject
            );
        }

        BuildPlayers();
    }

    private void BindExistingSeedBankContext()
    {
        BindSeedBankContext(GuestPlayerSeedBankContextRegistry.Current);
    }

    public void BindSeedBankContext(IGuestPlayerSeedBankContext context)
    {
        seedBankContext = context;
    }

    public void UnbindSeedBankContext(IGuestPlayerSeedBankContext context)
    {
        if (ReferenceEquals(seedBankContext, context))
            seedBankContext = null;
    }


    [ContextMenu(
        "Restaurar controles predeterminados"
    )]









    [ContextMenu("Reconstruir jugadores")]













    private bool ShouldRun()
    {
        if (
            LVManager.Instance == null ||
            !LVManager.Instance.GameIsStart
        )
        {
            return false;
        }

        if (
            MapManager.Instance == null ||
            MapManager.Instance.mapList == null ||
            MapManager.Instance.mapList.Count == 0
        )
        {
            return false;
        }

        if (
            seedBankContext == null ||
            LV.Instance == null
        )
        {
            return false;
        }

        return
            LV.Instance.CurrLVType !=
                LVType.IZombie &&
            LV.Instance.CurrLVType !=
                LVType.PvP;
    }

    private static bool TypingInInputField()
    {
        EventSystem es =
            EventSystem.current;

        if (
            es == null ||
            es.currentSelectedGameObject == null
        )
        {
            return false;
        }

        GameObject selected =
            es.currentSelectedGameObject;

        return
            selected.GetComponent<
                UnityEngine.UI.InputField
            >() != null ||
            selected.GetComponent(
                "TMP_InputField"
            ) != null;
    }

    private void Update()
    {
        UpdateAutoAssignment();

        if (!ShouldRun())
        {
            for (
                int i = 0;
                i < Players.Count;
                i++
            )
            {
                if (Players[i] != null)
                    Players[i].Clear();
            }

            return;
        }

        if (TypingInInputField())
            return;

        MapBase map =
            MapManager.Instance.mapList[0];

        if (
            map == null ||
            map.GridList == null ||
            map.GridList.Count == 0
        )
        {
            return;
        }

        List<Grid> grids =
            map.GridList;

        cardBuffer.Clear();

        IReadOnlyList<PlantCard> cards =
            seedBankContext.SlotCards;

        for (
            int i = 0;
            i < cards.Count;
            i++
        )
        {
            PlantCard card =
                cards[i];

            if (
                card != null &&
                card.gameObject.activeInHierarchy &&
                card.CardPlantType !=
                    PlantType.Nope
            )
            {
                cardBuffer.Add(
                    card
                );
            }
        }

        beltCardSet.Clear();

        if (
            guestsUseConveyorBelt &&
            ConveyorBelt.Instance != null &&
            ConveyorBelt.Instance.BeltCards != null
        )
        {
            List<Transform> beltCards =
                ConveyorBelt.Instance.BeltCards;

            for (
                int i = 0;
                i < beltCards.Count;
                i++
            )
            {
                Transform t =
                    beltCards[i];

                if (t == null)
                    continue;

                PlantCard card =
                    t.GetComponent<PlantCard>();

                if (
                    card != null &&
                    card.gameObject.activeInHierarchy &&
                    card.CardPlantType !=
                        PlantType.Nope &&
                    t.localPosition.x <=
                        beltMaxSelectableLocalX
                )
                {
                    cardBuffer.Add(
                        card
                    );

                    beltCardSet.Add(
                        card
                    );
                }
            }
        }

        float cell =
            GetCellSize(
                grids
            );

        for (
            int i = 0;
            i < Players.Count;
            i++
        )
        {
            GuestPlayer player =
                Players[i];

            if (player == null)
                continue;

            player.CellSize =
                cell;

            player.CursorSizeFactor =
                cursorSizeFactor;

            player.CursorOffset =
                cursorOffset;

            if (
                !player.Input.IsAvailable
            )
            {
                player.Clear();
                continue;
            }

            player.Tick(
                grids,
                cardBuffer
            );

            if (guestCanCollect)
            {
                CollectObjectsForPlayer(
                    player
                );
            }
        }
    }


    private float GetCellSize(
        List<Grid> grids)
    {
        if (
            grids == cellGridsRef &&
            grids.Count ==
                cellGridsCount
        )
        {
            return cellSize;
        }

        cellGridsRef =
            grids;

        cellGridsCount =
            grids.Count;

        float best =
            float.MaxValue;

        for (
            int i = 0;
            i < grids.Count;
            i++
        )
        {
            if (grids[i] == null)
                continue;

            for (
                int j = i + 1;
                j < grids.Count;
                j++
            )
            {
                if (grids[j] == null)
                    continue;

                Vector2 delta =
                    grids[j].Position -
                    grids[i].Position;

                if (
                    Mathf.Abs(delta.y) <
                        0.05f &&
                    Mathf.Abs(delta.x) >
                        0.1f
                )
                {
                    best =
                        Mathf.Min(
                            best,
                            Mathf.Abs(
                                delta.x
                            )
                        );
                }
            }
        }

        if (
            best <
            float.MaxValue
        )
        {
            cellSize =
                best;
        }

        return cellSize;
    }

    private void OnDestroy()
    {
        for (
            int i = 0;
            i < Players.Count;
            i++
        )
        {
            if (Players[i] != null)
                Players[i].Destroy();
        }

        Players.Clear();
        seedBankContext = null;

        if (Instance == this)
            Instance = null;
    }
}
