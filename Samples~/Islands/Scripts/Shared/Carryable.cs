using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    public enum CarryKind { Plain, CannonBall, Shovel, Ornament, Candle, Hat }

    /// <summary>
    /// Anything that can be picked up, put down, thrown, fired from a cannon or left on the ship or
    /// the train. At rest it is kinematic, so nothing drifts and a resting object costs no data.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Carryable : Interactable
    {
        private const float SettleSpeed = 0.2f;
        private const float SeaSeconds = 3f;

        [SerializeField] private CarryKind kind;
        [SerializeField] private string displayName = "thing";
        [SerializeField] private Rigidbody body;
        [SerializeField] private Collider[] colliders;
        [Tooltip("Height of the object's middle above its pivot.")]
        [SerializeField] private float halfHeight = 0.3f;
        [Tooltip("Scene objects go back where they started after a swim; spawned ones are destroyed.")]
        [SerializeField] private bool returnsHome = true;

        private Transform _homeParent;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private float _calm, _sea, _splashAfter;
        private bool _loose;

        public CarryKind Kind => kind;
        public string DisplayName => displayName;
        public float HalfHeight => halfHeight;

        /// <summary>In someone's hands or inside something.</summary>
        public bool Held { get; private set; }

        public bool Loose => _loose;

        public override Vector3 Point => transform.position;

        private void Awake()
        {
            _homeParent = transform.parent;
            _homePosition = transform.localPosition;
            _homeRotation = transform.localRotation;
            body.isKinematic = true;
        }

        public override string Prompt(IslanderPlayer player) =>
            player.Held == null && !Held ? "Pick up the " + displayName : null;

        public override void Use(IslanderPlayer player) => player.PickUp(this);

        /// <summary>Carries this under <paramref name="parent"/> with its physics off.</summary>
        public void AttachTo(Transform parent)
        {
            SetPhysical(false);
            Held = true;
            transform.SetParent(parent, false);
            transform.localPosition = new Vector3(0f, -halfHeight, 0f);
            transform.localRotation = Quaternion.identity;
        }

        /// <summary>Fixes this in place as part of something else (a tree branch, a wagon).</summary>
        public void RestOn(Transform parent, Vector3 position, Quaternion rotation)
        {
            SetPhysical(true);
            body.isKinematic = true;
            _loose = false;
            Held = false;
            transform.SetParent(parent, true);
            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>Hides this inside something, such as a cannon.</summary>
        public void Stow(Transform inside)
        {
            AttachTo(inside);
            gameObject.SetActive(false);
        }

        /// <summary>Sets this down on whatever is below the point; on the ship it travels along.</summary>
        public void PlaceAt(Vector3 point)
        {
            if (Probe.Ground(point, transform, out RaycastHit hit, 0.6f, 6f))
            {
                var spot = hit.collider.GetComponentInParent<CargoSpot>();
                if (spot != null)
                {
                    spot.Take(this, hit.point);
                    return;
                }
                point = hit.point;
            }
            Launch(point + Vector3.up * 0.05f, Vector3.zero);
        }

        /// <summary>Lets go with a velocity: a drop, a throw or a cannon shot.</summary>
        public void Launch(Vector3 position, Vector3 velocity)
        {
            Held = false;
            transform.SetParent(null, true);
            gameObject.SetActive(true);
            transform.position = position;
            SetPhysical(true);
            body.isKinematic = false;
            body.position = position;
            body.linearVelocity = velocity;
            body.angularVelocity = Random.insideUnitSphere * velocity.magnitude * 0.3f;
            _loose = true;
            _calm = _sea = 0f;
        }

        /// <summary>A nudge from a walking player or from something that hit it.</summary>
        public void Push(Vector3 velocity)
        {
            if (Held || !enabled) return; // Disabled: fixed to a tree or still wrapped.
            if (!_loose)
            {
                transform.SetParent(null, true);
                body.isKinematic = false;
                _loose = true;
            }
            _calm = _sea = 0f;
            body.linearVelocity = new Vector3(velocity.x, Mathf.Max(body.linearVelocity.y, velocity.y), velocity.z);
        }

        private void SetPhysical(bool on)
        {
            if (!on)
            {
                body.isKinematic = true;
                _loose = false;
            }
            body.detectCollisions = on;
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = on;
        }

        private void FixedUpdate()
        {
            if (!_loose) return;
            float height = transform.position.y;
            if (height < 0f)
            {
                if (_sea == 0f && Time.time > _splashAfter)
                {
                    _splashAfter = Time.time + 1f;
                    var game = IslandsGame.Instance;
                    game.Effects.Burst(Fx.Splash, new Vector3(transform.position.x, 0.1f, transform.position.z), 6, 2f, 0.22f, 0.6f);
                    game.Sound.Play(Sfx.Splash, transform.position, 0.6f, 1.3f);
                }
                _sea += Time.fixedDeltaTime;
                if (height < -0.4f && (_sea > SeaSeconds || height < -6f)) ReturnHome();
                return;
            }

            _calm = body.linearVelocity.sqrMagnitude < SettleSpeed * SettleSpeed ? _calm + Time.fixedDeltaTime : 0f;
            if (_calm > 0.8f) Settle();
        }

        private void Settle()
        {
            body.isKinematic = true;
            _loose = false;
            // Something thrown onto the deck stays with the ship from now on.
            if (Probe.Ground(transform.position + Vector3.up * halfHeight, transform, out RaycastHit hit, 0f, halfHeight + 0.4f))
            {
                var spot = hit.collider.GetComponentInParent<CargoSpot>();
                if (spot != null && !spot.Snaps) transform.SetParent(spot.Root, true);
            }
        }

        public void ReturnHome()
        {
            if (!returnsHome)
            {
                Destroy(gameObject);
                return;
            }
            _loose = false;
            body.isKinematic = true;
            transform.SetParent(_homeParent, true);
            transform.localPosition = _homePosition;
            transform.localRotation = _homeRotation;
        }

        private void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (speed > 3f) IslandsGame.Instance.Sound.Play(Sfx.Thud, transform.position, Mathf.Clamp01(speed / 10f));

            // A fast thing knocks a resting one loose.
            var other = collision.collider.GetComponentInParent<Carryable>();
            if (other != null && _loose && speed > 2f) other.Push(body.linearVelocity * 0.6f + Vector3.up);
        }
    }
}
