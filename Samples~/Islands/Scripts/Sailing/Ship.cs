using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>
    /// The ship. Its own transform only moves and turns; heel and bob go on the model below it, so the
    /// deck stays steady to walk on. It never sinks: land just stops it.
    /// </summary>
    public sealed class Ship : MonoBehaviour
    {
        public const float TopSpeed = 10f;
        private const float Acceleration = TopSpeed / 4f;
        private const float Braking = 8f;
        private const float TurnRate = 35f;
        private const float WorldRadius = 200f;
        private const float Draught = -1.2f;

        [SerializeField] private Transform model;
        [SerializeField] private Transform sail;
        [SerializeField] private Transform[] flags;
        [SerializeField] private Transform helm;
        [SerializeField] private Transform deckSpot;
        [Tooltip("Points around the bow that must not run aground, in ship space.")]
        [SerializeField] private Vector3[] probes;
        [SerializeField] private float sailHeight = 4.7f;
        [SerializeField] private Dock startDock;

        private int _sail;
        private float _turn, _heel, _sailShown = 0.25f, _slide = 1f, _slideSeconds, _nextFlap;
        private Vector3 _modelRest, _sailRest, _fromPosition;
        private Quaternion _fromRotation;
        private Dock _destination;

        public Transform Model => model;
        public Transform Helm => helm;
        public Transform DeckSpot => deckSpot;
        public float Speed { get; private set; }
        public bool Manned { get; set; }

        /// <summary>The dock the ship is tied to, or null at sea.</summary>
        public Dock Moored { get; private set; }

        public bool Sliding => _destination != null;

        private void Start()
        {
            _modelRest = model.localPosition;
            _sailRest = sail.localPosition;
            Moored = startDock;
            transform.SetPositionAndRotation(startDock.Berth.position, startDock.Berth.rotation);
            startDock.SetGangplank(true);
            ApplySail(_sailShown);
        }

        /// <summary>Raises (+1) or lowers (-1) the sail: furled, half or full.</summary>
        public void ChangeSail(int step)
        {
            int next = Mathf.Clamp(_sail + step, 0, 2);
            if (next == _sail) return;
            _sail = next;
            IslandsGame.Instance.Sound.Play(Sfx.Flap, transform.position);
            if (_sail > 0 && Moored != null) Depart();
        }

        public void Steer(float turn) => _turn = turn;

        public void Release()
        {
            Manned = false;
            _turn = 0f;
            _sail = 0;
        }

        /// <summary>The dock close enough to tie up at, or null.</summary>
        public Dock DockInRange()
        {
            if (Moored != null || Sliding) return null;
            foreach (Dock dock in Dock.All)
            {
                if (Probe.Flat(dock.Berth.position, transform.position) <= dock.Reach) return dock;
            }
            return null;
        }

        /// <summary>Glides into a berth.</summary>
        public void MoorAt(Dock dock, float seconds)
        {
            _destination = dock;
            _slide = 0f;
            _slideSeconds = seconds;
            _fromPosition = transform.position;
            _fromRotation = transform.rotation;
            _sail = 0;
            Speed = 0f;
        }

        /// <summary>The dock bell: the ship appears offshore and sails itself in.</summary>
        public void Summon(Dock dock)
        {
            if (Moored == dock || _destination == dock) return;
            if (Moored != null) Moored.SetGangplank(false);
            Moored = null;
            transform.SetPositionAndRotation(dock.Approach.position, dock.Approach.rotation);
            MoorAt(dock, 4f);
        }

        private void Depart()
        {
            Moored.SetGangplank(false);
            var journal = IslandsGame.Instance.Journal;
            journal.Did("Set sail from " + Moored.IslandName, LogColor.Teal);
            Moored = null;
        }

        private void Update()
        {
            float step = Time.deltaTime;
            if (Sliding) Slide(step);
            else Sail(step);
            Animate(step);
        }

        private void Slide(float step)
        {
            _slide = Mathf.Min(1f, _slide + step / _slideSeconds);
            float eased = Mathf.SmoothStep(0f, 1f, _slide);
            transform.SetPositionAndRotation(
                Vector3.Lerp(_fromPosition, _destination.Berth.position, eased),
                Quaternion.Slerp(_fromRotation, _destination.Berth.rotation, eased));
            if (_slide < 1f) return;

            Moored = _destination;
            _destination = null;
            Moored.SetGangplank(true);
            var game = IslandsGame.Instance;
            game.Sound.Play(Sfx.Thud, transform.position, 0.8f, 0.6f);
            game.Journal.Did("Arrived at " + Moored.IslandName, LogColor.Teal);
        }

        private void Sail(float step)
        {
            float wanted = Manned ? _sail * TopSpeed * 0.5f : 0f;
            Speed = Mathf.MoveTowards(Speed, wanted, (wanted < Speed ? Braking : Acceleration) * step);

            float turn = _turn;
            // Past the edge of the world the wind brings the ship round.
            Vector3 position = transform.position;
            bool tooFar = new Vector2(position.x, position.z).magnitude > WorldRadius;
            if (tooFar && Vector3.Dot(transform.forward, -position.normalized) < 0.8f)
                turn = Mathf.Sign(Vector3.Dot(transform.right, -position));

            if (turn != 0f && Manned)
            {
                if (Moored != null) Depart();
                float rate = TurnRate * Mathf.Lerp(0.55f, 1f, Speed / TopSpeed);
                transform.Rotate(0f, turn * rate * step, 0f);
            }

            if (Speed <= 0f) return;
            Vector3 move = transform.forward * (Speed * step);
            if (Aground(move))
            {
                if (Speed > 2f)
                {
                    IslandsGame.Instance.Sound.Play(Sfx.Thud, position, 1f, 0.5f);
                    IslandsGame.Instance.Camera.Kick(0.15f);
                }
                Speed = 0f;
                return;
            }
            transform.position += move;
        }

        private bool Aground(Vector3 move)
        {
            for (int i = 0; i < probes.Length; i++)
            {
                Vector3 point = transform.TransformPoint(probes[i]) + move;
                point.y = 12f;
                // Only land and rocks stop the ship, not things floating about.
                if (Probe.Cast(point, Vector3.down, 12f - Draught, 0f, transform, out RaycastHit hit) &&
                    hit.collider.TryGetComponent(out Surface _)) return true;
            }
            return false;
        }

        private void Animate(float step)
        {
            float furl = 0.25f + 0.375f * _sail;
            if (!Mathf.Approximately(_sailShown, furl))
            {
                _sailShown = Mathf.MoveTowards(_sailShown, furl, step * 0.8f);
                ApplySail(_sailShown);
            }

            bool moving = Speed > 0.05f || Sliding || (Manned && _turn != 0f);
            _heel = Mathf.MoveTowards(_heel, moving ? -_turn * 6f * Mathf.Clamp01(0.3f + Speed / TopSpeed) : 0f, step * 10f);

            // At anchor the ship holds still: nothing to see, nothing to record.
            if (!moving && _heel == 0f)
            {
                if (model.localPosition != _modelRest) model.SetLocalPositionAndRotation(_modelRest, Quaternion.identity);
                return;
            }

            float bob = Mathf.Sin(Time.time * 2.1f) * 0.1f * Mathf.Clamp01(Speed / 3f);
            model.SetLocalPositionAndRotation(_modelRest + Vector3.up * bob, Quaternion.Euler(Mathf.Sin(Time.time * 1.7f) * Speed * 0.12f, 0f, _heel));
            for (int i = 0; i < flags.Length; i++)
                flags[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 5f + i) * 9f, 0f);

            if (Speed > 4f && Time.time > _nextFlap)
            {
                _nextFlap = Time.time + Random.Range(2.5f, 4.5f);
                IslandsGame.Instance.Sound.Play(Sfx.Flap, transform.position, 0.5f, Random.Range(0.8f, 1.1f));
            }
        }

        // The sail hangs from its yard: scaling it has to keep the top where it is.
        private void ApplySail(float amount)
        {
            sail.localScale = new Vector3(1f, amount, 1f);
            sail.localPosition = _sailRest + Vector3.up * (sailHeight * (1f - amount));
        }
    }
}
