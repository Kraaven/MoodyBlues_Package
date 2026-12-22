using System.Collections;
using System.Collections.Generic;
using MoodyBlues;
using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    public enum DungeonPhase
    {
        Title,
        Starting,
        Rising,
        Exploring,
        Returning,
        Ending,
        Result,
        Sinking,
    }

    /// <summary>
    /// The beats of a run: press the book, watch the dungeon rise, fetch the relic, race the collapse
    /// home. It owns the order in which everything updates and every recorded log about the run.
    /// Start reading here.
    /// </summary>
    public sealed partial class DungeonGame : MonoBehaviour, IDungeonWorld
    {
        private const float SettleSeconds = 0.5f;
        private const float EndPoseSeconds = 2f;
        private const float BookRange = 3f;
        private const float PortalRange = 1.3f;
        private const float PlatformLimit = 5f;
        private const int FreeToMoveRing = 3;
        private const int RunsBeforeNotice = 30;

        [Header("World")]
        [SerializeField] private DungeonPalette palette;
        [SerializeField] private RingSpawner spawner;
        [SerializeField] private CollapseDirector collapse;
        [SerializeField] private CrystalTrail trail;
        [SerializeField] private TorchLights torchLights;

        [Header("Characters")]
        [SerializeField] private RoguePlayer player;
        [SerializeField] private SkeletonDirector skeletons;

        [Header("Presentation")]
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private EffectPool effects;
        [SerializeField] private SynthAudio synth;
        [SerializeField] private Minimap minimap;
        [SerializeField] private DungeonHud hud;

        [Header("Platform")]
        [SerializeField] private Portal portal;
        [SerializeField] private Transform book;
        [SerializeField] private Transform playerStart;

        private readonly DungeonInput _input = new DungeonInput();
        private readonly SampleRecording _recording = new SampleRecording();
        private readonly PropRegistry _props = new PropRegistry();
        private RunStats _stats = new RunStats();
        private Relic _relic;
        private string _replaySeed;
        private float _bestSeconds = float.MaxValue;
        private float _lastCoinTime = -10f;
        private int _coinChain;
        private float _phaseTime;
        private int _runs;

        public DungeonPhase Phase { get; private set; }

        /// <summary>The map of the current or last run, null before the first.</summary>
        public DungeonLayout Layout { get; private set; }

        public RoguePlayer Player => player;
        public SkeletonDirector Skeletons => skeletons;
        public EffectPool Effects => effects;
        public SynthAudio Audio => synth;

        /// <summary>Where the relic is: above its chest, or on the player's back.</summary>
        public Vector3 RelicPosition =>
            _relic != null ? _relic.transform.position
            : Layout != null ? Layout.CellCentre(Layout.Index(Layout.Relic)) + Vector3.up * DungeonMetrics.RelicHeight
            : Vector3.zero;

        /// <summary>A run is under way and the player can still win or lose it.</summary>
        private bool InPlay => Phase == DungeonPhase.Rising || Phase == DungeonPhase.Exploring || Phase == DungeonPhase.Returning;

        private void Awake()
        {
            effects.Bind(palette);
            player.Bind(this);
            skeletons.Bind(this);
            spawner.Spawned += OnSpawned;
            spawner.RingLanded += OnRingLanded;
            spawner.Finished += OnDungeonReady;
            collapse.CellFell += OnCellFell;
        }

        private void Start() => ShowTitle(SeedText.Random(System.Environment.TickCount));

        /// <summary>
        /// Starts a run with this seed, as pressing the book does. Ignored while a run is under way.
        /// </summary>
        public void Begin(string seed)
        {
            _replaySeed = null;
            // A new run may interrupt the end card or the sinking of the last dungeon.
            if (Phase == DungeonPhase.Result || Phase == DungeonPhase.Sinking)
            {
                if (Phase == DungeonPhase.Result) TearDown();
                spawner.Clear();
                ShowTitle(seed);
            }

            if (Phase != DungeonPhase.Title) return;
            Enter(DungeonPhase.Starting);
            StartCoroutine(Run(seed));
        }

        private void Update()
        {
            // A long frame, such as a garbage collection, must not throw anyone through a wall.
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _phaseTime += dt;
            _input.Read(hud.IsTypingSeed);

            spawner.Tick(dt);
            switch (Phase)
            {
                case DungeonPhase.Title:
                    TickTitle(dt);
                    break;
                case DungeonPhase.Starting:
                    player.Tick(dt, _input.Move, false, false);
                    break;
                case DungeonPhase.Rising:
                case DungeonPhase.Exploring:
                case DungeonPhase.Returning:
                    TickRun(dt);
                    break;
                case DungeonPhase.Ending:
                    player.Tick(dt, Vector2.zero, false, false);
                    TickWorld(dt);
                    break;
                case DungeonPhase.Result:
                    TickResult(dt);
                    break;
                case DungeonPhase.Sinking:
                    player.Tick(dt, Vector2.zero, false, false);
                    if (!spawner.IsSinking) FinishSinking();
                    break;
            }

            portal.Tick(dt);
            effects.Tick(dt);
            torchLights.Tick(dt, player.transform.position);
            minimap.Tick(dt);
            hud.SetRecording(_recording.IsLive);
        }

        // Mobile systems may end a paused app without warning.
        private void OnApplicationPause(bool paused)
        {
            if (paused) _recording.Stop();
        }

        private void TickTitle(float dt)
        {
            player.Tick(dt, _input.Move, false, _input.Dodge);

            bool atBook = Flat.Distance(player.transform.position, book.position) < BookRange;
            hud.SetPrompt(hud.IsTypingSeed ? "Press Enter to begin"
                : atBook ? "Press E at the book to begin" : "Walk to the book to begin");

            if (_input.Confirm || (_input.Interact && atBook)) Begin(hud.Seed);
        }

        private IEnumerator Run(string seed)
        {
            hud.ShowRun();
            hud.SetStats(player.Hearts, player.MaxHearts, 0, 0f);
            hud.SetPrompt("The book stirs...");

            // The recorder needs the scene to have run for a moment before it can start.
            while (Time.timeSinceLevelLoad < SettleSeconds) yield return null;

            // The whole layout and every placement exist before anything appears.
            Layout = DungeonGenerator.Generate(seed);
            List<SpawnItem> plan = DungeonPlanner.Plan(Layout);
            if (Layout.UsedFallback) Debug.LogError($"Dungeon: no layout for seed {Layout.SeedName}, using {SeedText.Default}.");
            hud.Seed = Layout.SeedName;

            yield return _recording.Start();

            LogLayout();
            _runs++;
            _stats = new RunStats();
            player.MovementLimit = PlatformLimit;
            player.PlayGesture(Clips.Cast, 1.4f);
            synth.Play(Sound.Chime, 0.6f);
            cameraRig.SetTitle(false);
            cameraRig.ShowOverview(DungeonArea());
            torchLights.SetOverview(true);
            skeletons.Begin(Layout);
            minimap.Begin(Layout);
            spawner.Build(plan, palette);
            hud.SetStats(player.Hearts, player.MaxHearts, 0, 0f);
            hud.SetPrompt("The dungeon rises...");
            Enter(DungeonPhase.Rising);
        }

        private void TickRun(float dt)
        {
            _stats.Seconds += dt;
            player.Tick(dt, _input.Move, _input.Attack, _input.Dodge);
            TickWorld(dt);

            // The blow or the spike that ended the run has already moved the phase on.
            if (!InPlay) return;

            Vector3 position = player.transform.position;
            int cell = Layout.CellAt(position);
            minimap.Visit(cell);
            hud.SetStats(player.Hearts, player.MaxHearts, _stats.Coins, _stats.Seconds);

            if (collapse.IsGone(cell))
            {
                player.Fall();
                EndRun(false, "Lost to the void");
                return;
            }

            if (Phase == DungeonPhase.Rising) return;

            DungeonProp near = _props.Interactable(position);
            hud.SetPrompt(near != null ? near.Prompt
                : Phase == DungeonPhase.Returning ? "Run! Follow the crystals back to the portal"
                : "Find the diamond");
            if (near != null && _input.Interact) near.Interact();

            if (Phase == DungeonPhase.Returning && Flat.Distance(position, portal.transform.position) < PortalRange)
            {
                EndRun(true, null);
            }
        }

        // Everything that lives in the dungeon once it stands.
        private void TickWorld(float dt)
        {
            if (!spawner.IsBuilding)
            {
                _props.Tick(dt);
                skeletons.Tick(dt);
            }

            if (!collapse.IsRunning) return;

            int cell = Layout.CellAt(player.transform.position);
            collapse.Tick(dt, Mathf.Max(0, Layout.Distance(cell)));
            trail.Tick(dt, player.transform.position);
            synth.SetRumble(!InPlay ? 0f : collapse.IsRumbling ? 1f : 0.45f);
            cameraRig.Shake((collapse.IsRumbling ? 0.5f : 0.12f) * dt);
        }

        private void OnSpawned(DungeonPiece piece)
        {
            if (piece.Item.IsSkeleton)
            {
                skeletons.Add(piece.Transform.GetComponent<Skeleton>());
                return;
            }

            if (piece.Prop == null) return;
            piece.Prop.Bind(this);
            _props.Add(piece.Prop);
            if (piece.Prop is Relic relic) _relic = relic;
        }

        private void OnRingLanded(int ring, int pieces)
        {
            if (pieces > 0)
            {
                synth.Play(Sound.Thud, 1f - ring * 0.02f, 1f / (1f + ring * 0.15f));
                cameraRig.Shake(0.22f / (1f + ring * 0.4f));
            }
            if (ring == FreeToMoveRing) player.MovementLimit = 0f;
            torchLights.Gather(spawner.Pieces);
        }

        private void OnDungeonReady()
        {
            if (Phase != DungeonPhase.Rising) return;

            player.MovementLimit = 0f;
            cameraRig.EndOverview();
            torchLights.SetOverview(false);
            torchLights.Gather(spawner.Pieces);
            MoodyBluesLog.Info($"Dungeon ready: {spawner.Pieces.Count} pieces");
            Enter(DungeonPhase.Exploring);
        }

        // The ground the finished dungeon will cover, for the camera to frame.
        private Bounds DungeonArea()
        {
            var area = new Bounds(Vector3.zero, Vector3.zero);
            for (int cell = 0; cell < Layout.CellCount; cell++)
            {
                if (Layout.IsReachable(cell)) area.Encapsulate(Layout.CellCentre(cell));
            }
            area.Expand(new Vector3(DungeonLayout.CellSize, 0f, DungeonLayout.CellSize));
            return area;
        }

        private void OnCellFell(int cell)
        {
            skeletons.CellFell(cell);
            minimap.Collapse(cell);
            effects.Dust(Layout.CellCentre(cell), 3);
            synth.Play(Sound.Thud, Random.Range(0.6f, 0.8f), 0.5f);
        }

        private void Enter(DungeonPhase phase)
        {
            Phase = phase;
            _phaseTime = 0f;
        }
    }
}
