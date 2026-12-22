using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MoodyBlues.Samples.Islands
{
    public enum GamePhase { Title, Waking, Playing, FallingAsleep, DayCard }

    /// <summary>
    /// The shape of a session: title, waking (recording starts), a free day, sleeping (recording stops),
    /// the day's card and, if the player likes, a fresh start. Also the one place other scripts find the shared services.
    /// </summary>
    public sealed class IslandsGame : MonoBehaviour
    {
        private const float RecordedSleepSeconds = 3f;
        private const float ConfirmPatience = 20f;

        // Survives the scene reload between two days, so someone new wakes up each day.
        private static int _day = 1;

        public static IslandsGame Instance { get; private set; }

        [SerializeField] private IslanderPlayer player;
        [SerializeField] private Ship ship;
        [SerializeField] private OrbitCamera orbitCamera;
        [SerializeField] private IslandsHud hud;
        [SerializeField] private EffectPool effects;
        [SerializeField] private SynthAudio sound;
        [SerializeField] private SampleRecording recording;
        [SerializeField] private Fireworks fireworks;
        [SerializeField] private IslandArea[] islands;
        [SerializeField] private Beacon[] beacons;
        [SerializeField] private Bed startBed;

        private Bed _bed;
        private bool _canStartAgain;
        private IslandArea _island;
        private float _nextIslandCheck;

        public GamePhase Phase { get; private set; }
        public int Day => _day;
        public IslanderPlayer Player => player;
        public Ship Ship => ship;
        public OrbitCamera Camera => orbitCamera;
        public IslandsHud Hud => hud;
        public EffectPool Effects => effects;
        public SynthAudio Sound => sound;
        public DayJournal Journal { get; } = new DayJournal();

        /// <summary>Name of the island the player is on or nearest to.</summary>
        public string IslandName => _island != null ? _island.DisplayName : "the open sea";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void FirstDay() => _day = 1;

        private void Awake() => Instance = this;

        private void Start()
        {
            _bed = startBed;
            _island = IslandAt(player.transform.position);
            player.SetCharacter(Day - 1);
            player.StartInBed(_bed);
            hud.AgainPressed += StartAgain;
            _bed.Cover(true, true);
            hud.ShowTitle(true);
            hud.SetRecording(false, string.Empty);
            hud.SetPrompt("Press E to wake up");
            orbitCamera.Orbit(islands[0].transform.position);
        }

        private void Update()
        {
            IslandsInput.CaptureCursorOnClick();
            hud.SetCoins(Journal.Coins);

            // The recorder needs a moment after loading before it can start.
            if (Phase == GamePhase.Title && IslandsInput.InteractPressed && Time.timeSinceLevelLoad > 0.5f) WakeUp();
            else if (Phase == GamePhase.DayCard && IslandsInput.InteractPressed) StartAgain();

            if (Phase != GamePhase.Playing) return;
            // A paused app stops its recording; keep the red dot honest.
            hud.SetRecording(recording.Recording, recording.Recording ? "Recording" : "Not recording");
            hud.SetPrompt(player.Activity != null ? player.Activity.Hint : player.Interactor.Prompt);
            if (Time.time >= _nextIslandCheck) CheckIsland();
        }

        /// <summary>Starts the day. Only from the title.</summary>
        public void WakeUp()
        {
            if (Phase != GamePhase.Title) return;
            Phase = GamePhase.Waking;
            Cursor.lockState = CursorLockMode.Locked;
            hud.ShowTitle(false);
            hud.SetPrompt(null);
            orbitCamera.Follow();
            Journal.NewDay();
            // Logs written while the recording is starting are kept and sent with it.
            recording.Begin(() => StartCoroutine(GetUp()));
            Journal.Log("Woke up on " + IslandName, LogColor.Gray);
        }

        private IEnumerator GetUp()
        {
            yield return new WaitForSeconds(0.6f);
            _bed.Cover(false, false);
            player.SitUp();
            yield return new WaitForSeconds(0.9f);
            player.StandUp(_bed);
            sound.Play(Sfx.Chime, player.transform.position, 0.6f);
            hud.Banner(IslandName);
            Phase = GamePhase.Playing;
        }

        /// <summary>Ends the day in a bed.</summary>
        public void Sleep(Bed bed)
        {
            if (Phase != GamePhase.Playing) return;
            Phase = GamePhase.FallingAsleep;
            _bed = bed;
            hud.SetPrompt(null);
            StartCoroutine(FallAsleep(bed));
        }

        private IEnumerator FallAsleep(Bed bed)
        {
            float seconds = Time.time - Journal.StartedAt;
            Journal.Log("Went to sleep on " + IslandName + " after " + (int)(seconds / 60f) + ":" + ((int)seconds % 60).ToString("00"), LogColor.Violet);
            yield return player.LieDown(bed);
            bed.Cover(true, false);
            sound.Play(Sfx.Lullaby, player.transform.position);
            for (int i = 0; i < 3; i++)
            {
                effects.Emit(Fx.Zed, bed.HeadPosition + Vector3.up * 0.4f, new Vector3(0.15f, 0.55f, 0f), 0.12f, 0.45f, 1.8f);
                yield return new WaitForSeconds(RecordedSleepSeconds / 3f);
            }
            hud.FadeTo(1f);
            yield return new WaitForSeconds(1f);

            Phase = GamePhase.DayCard;
            hud.SetRecording(false, string.Empty);
            hud.ShowCard("Good night", Journal.Card());
            hud.SetCardStatus("Finishing the recording...");
            Cursor.lockState = CursorLockMode.None;

            // The button waits for the answer, so a reload cannot cut off the end of a recording.
            StopResult? result = null;
            recording.End(answer => result = answer);
            float deadline = Time.unscaledTime + ConfirmPatience;
            while (result == null && Time.unscaledTime < deadline) yield return null;

            hud.SetCardStatus(
                result == StopResult.Completed ? "Recorded as " + SampleRecording.Label + ". Open your project on MoodyBlues to watch it."
                : result == StopResult.NotRecording ? "This day was not recorded."
                : "The end of this recording could not be confirmed.");
            hud.OfferAgain();
            _canStartAgain = true;
        }

        // A fresh world: everything is back in its place, and someone new wakes up.
        private void StartAgain()
        {
            if (!_canStartAgain) return;
            _canStartAgain = false;
            _day++;
            Scene scene = gameObject.scene;
#if UNITY_EDITOR
            // An imported sample is not in the build settings, which LoadScene needs.
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }

        /// <summary>One of the three islands is finished. When all are, the sky celebrates.</summary>
        public void BeaconLit()
        {
            foreach (Beacon beacon in beacons)
            {
                if (!beacon.IsLit) return;
            }
            fireworks.Play();
            Journal.Did("Set off the fireworks", LogColor.Violet);
        }

        private IslandArea IslandAt(Vector3 position)
        {
            foreach (IslandArea island in islands)
            {
                if (island.Contains(position)) return island;
            }
            return null;
        }

        private void CheckIsland()
        {
            _nextIslandCheck = Time.time + 0.5f;
            IslandArea here = IslandAt(player.transform.position);
            if (here == null || here == _island) return;
            _island = here;
            hud.Banner(here.DisplayName);
            if (here.Visit()) Journal.Did("Discovered " + here.DisplayName, LogColor.Violet);
        }
    }
}
