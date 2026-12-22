using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// A camera with a fixed heading and three shots: a low one for the title, the follow shot of play,
    /// and an overview that frames the whole dungeon while it rises. It opens up the fog and lifts the
    /// ambient light in the overview, or the far rings would be lost in the dark.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;

        [Header("Following")]
        [SerializeField] private float pitch = 58f;
        [SerializeField] private float distance = 13f;
        [SerializeField] private float smoothTime = 0.12f;

        [Header("Title")]
        [SerializeField] private float titlePitch = 38f;
        [SerializeField] private float titleDistance = 19f;
        [SerializeField] private Vector3 titleFocus = new Vector3(0f, 1.6f, 1.5f);
        [SerializeField] private float titleSeconds = 1.6f;

        [Header("Watching the dungeon rise")]
        [SerializeField] private float overviewPitch = 62f;
        [Tooltip("Share of the screen the dungeon may fill.")]
        [SerializeField] private float overviewFill = 0.88f;
        [SerializeField] private float overviewSeconds = 1.3f;
        [SerializeField] private float overviewAmbient = 1.45f;

        [Header("Fog")]
        [SerializeField] private Vector2 fog = new Vector2(25f, 60f);

        private Camera _camera;
        private Color _ambient;
        private Vector3 _focus;
        private Vector3 _focusVelocity;
        private Vector3 _kick;
        private Vector3 _overviewFocus;
        private float _overviewDistance = 40f;
        private float _shake;
        private float _title;
        private float _overview;
        private bool _wantTitle;
        private bool _wantOverview;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _ambient = RenderSettings.ambientLight;
            // The game opens on the title shot, so there is nothing to ease in from.
            _title = 1f;
            _wantTitle = true;
        }

        private void Start() => Snap();

        public void SetTitle(bool title) => _wantTitle = title;

        /// <summary>Pulls back until this area fills the screen.</summary>
        public void ShowOverview(Bounds area)
        {
            _wantOverview = true;
            Frame(area);
        }

        public void EndOverview() => _wantOverview = false;

        /// <summary>Adds a shake of this many metres that dies away quickly.</summary>
        public void Shake(float amount) => _shake = Mathf.Min(0.5f, _shake + amount);

        /// <summary>A shove in the direction of a blow.</summary>
        public void Kick(Vector3 direction, float amount) => _kick += direction * amount;

        /// <summary>Jumps to the player, after they have been moved.</summary>
        public void Snap()
        {
            _focus = target.position;
            _focusVelocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;

            // A falling player is watched from the edge, not followed into the void.
            Vector3 follow = target.position;
            follow.y = Mathf.Max(follow.y, -2f);
            _focus = Vector3.SmoothDamp(_focus, follow, ref _focusVelocity, smoothTime);

            _title = Mathf.MoveTowards(_title, _wantTitle ? 1f : 0f, dt / titleSeconds);
            _overview = Mathf.MoveTowards(_overview, _wantOverview ? 1f : 0f, dt / overviewSeconds);
            float title = Mathf.SmoothStep(0f, 1f, _title);
            float overview = Mathf.SmoothStep(0f, 1f, _overview);

            // The title shot leans a little towards the player as they walk about.
            Vector3 focus = Vector3.Lerp(_focus, titleFocus + _focus * 0.15f, title);
            float angle = Mathf.Lerp(pitch, titlePitch, title);
            float back = Mathf.Lerp(distance, titleDistance, title);

            focus = Vector3.Lerp(focus, _overviewFocus, overview);
            angle = Mathf.Lerp(angle, overviewPitch, overview);
            back = Mathf.Lerp(back, _overviewDistance, overview);

            Quaternion rotation = Quaternion.Euler(angle, 0f, 0f);
            Vector3 position = focus - rotation * Vector3.forward * back;

            _shake = Mathf.MoveTowards(_shake, 0f, dt * Mathf.Max(0.3f, _shake * 4f));
            _kick = Vector3.Lerp(_kick, Vector3.zero, 1f - Mathf.Exp(-14f * dt));
            transform.SetPositionAndRotation(position + Random.insideUnitSphere * _shake + _kick, rotation);

            float deeper = Mathf.Max(0f, _overviewDistance - distance) * overview;
            RenderSettings.fogStartDistance = fog.x + deeper;
            RenderSettings.fogEndDistance = fog.y + deeper * 1.5f;
            RenderSettings.ambientLight = _ambient * Mathf.Lerp(1f, overviewAmbient, overview);
        }

        // Finds the point to look at and how far back to stand so that every corner is on screen.
        private void Frame(Bounds area)
        {
            Quaternion rotation = Quaternion.Euler(overviewPitch, 0f, 0f);
            Quaternion inverse = Quaternion.Inverse(rotation);
            float tall = Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * overviewFill;
            float wide = tall * _camera.aspect;

            _overviewFocus = area.center;
            // Perspective makes the near half look larger, so the aim is corrected a few times.
            for (int pass = 0; pass < 4; pass++)
            {
                _overviewDistance = 0f;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 local = inverse * (Corner(area, i) - _overviewFocus);
                    float needed = Mathf.Max(Mathf.Abs(local.x) / wide, Mathf.Abs(local.y) / tall) - local.z;
                    _overviewDistance = Mathf.Max(_overviewDistance, needed);
                }

                float lowest = float.MaxValue, highest = float.MinValue;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 local = inverse * (Corner(area, i) - _overviewFocus);
                    float onScreen = local.y / (_overviewDistance + local.z);
                    lowest = Mathf.Min(lowest, onScreen);
                    highest = Mathf.Max(highest, onScreen);
                }
                _overviewFocus += rotation * Vector3.up * ((lowest + highest) * 0.5f * _overviewDistance);
            }
        }

        private static Vector3 Corner(Bounds area, int index) => new Vector3(
            index % 2 == 0 ? area.min.x : area.max.x, 0f, index < 2 ? area.min.z : area.max.z);
    }
}
