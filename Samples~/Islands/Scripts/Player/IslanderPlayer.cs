using System.Collections;
using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>The player: walking, jumping, carrying, falling in the water and lying down.</summary>
    public sealed class IslanderPlayer : MonoBehaviour
    {
        private const float WalkSpeed = 3.5f;
        private const float RunSpeed = 6f;
        private const float Gravity = 15f;
        private const float JumpHeight = 1.1f;
        private const float WaterDepth = -0.35f;

        [SerializeField] private CharacterController controller;
        [SerializeField] private Interactor interactor;
        [SerializeField] private Transform model;
        [SerializeField] private CharacterAnim[] characters;
        [SerializeField] private Transform hands;
        [SerializeField] private Transform shoulder;

        private int _character;
        private float _vertical, _actionUntil, _nextStep, _nextDryCheck;
        private Vector3 _dryPlace;

        public Interactor Interactor => interactor;
        public Carryable Held { get; private set; }
        public IActivity Activity { get; private set; }
        public Transform Hands => hands;
        public Transform Shoulder => shoulder;
        public Transform Model => model;
        public CharacterController Controller => controller;
        public CharacterAnim Anim => characters[_character];
        public Vector3 Facing => model.forward;
        public bool Grounded { get; private set; }

        /// <summary>Horizontal speed, for animals that are shy of running people.</summary>
        public float Speed { get; private set; }

        // The pack has no sleeping clip; this one ends lying flat on the back.
        private const string LyingClip = "die";

        private void Awake() => _dryPlace = transform.position;

        private void Update()
        {
            var game = IslandsGame.Instance;
            if (game.Phase != GamePhase.Playing) return;

            if (Activity != null)
            {
                Speed = 0f;
                interactor.Clear();
                Activity.Tick(this);
            }
            else
            {
                interactor.Tick(this);
                // Using something may have just started an activity or gone to bed. Both switch the
                // controller off, and a sleeper is being moved by LieDown.
                if (game.Phase != GamePhase.Playing) return;
                if (Activity == null) Walk();
            }

            if (transform.position.y < WaterDepth) FallInWater();
        }

        private void Walk()
        {
            float step = Time.deltaTime;
            Transform view = IslandsGame.Instance.Camera.transform;
            Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(view.right, Vector3.up).normalized;
            Vector2 input = IslandsInput.Move;
            Vector3 move = (forward * input.y + right * input.x) * (IslandsInput.RunHeld ? RunSpeed : WalkSpeed);
            Speed = move.magnitude;

            if (Speed > 0.1f)
                model.rotation = Quaternion.Slerp(model.rotation, Quaternion.LookRotation(move), 1f - Mathf.Exp(-14f * step));

            if (Grounded && _vertical < 0f) _vertical = -4f; // Keeps the feet on slopes going down.
            if (Grounded && IslandsInput.JumpPressed) _vertical = Mathf.Sqrt(2f * Gravity * JumpHeight);
            _vertical -= Gravity * step;

            // The ship may have moved the player since the last physics step.
            if (transform.parent != null) Physics.SyncTransforms();
            CollisionFlags flags = controller.Move((move + Vector3.up * _vertical) * step);
            Grounded = (flags & CollisionFlags.Below) != 0;

            RideWhatIsUnderfoot();
            Animate();
        }

        private void Animate()
        {
            if (Time.time < _actionUntil) return;
            if (!Grounded && Mathf.Abs(_vertical) > 2f) Anim.Play(_vertical > 0f ? "jump" : "fall");
            else if (Speed > WalkSpeed + 0.1f) Anim.Play("sprint");
            else if (Speed > 0.1f) Anim.Play("walk");
            else Anim.Play(Held != null ? "holding-both" : "idle");

            if (Grounded && Speed > 0.1f && Time.time >= _nextStep) Footstep();
        }

        private void Footstep()
        {
            _nextStep = Time.time + (Speed > WalkSpeed + 0.1f ? 0.27f : 0.36f);
            Sfx sound = Sfx.StepWood;
            if (Probe.Ground(transform.position, transform, out RaycastHit hit, 0.3f, 0.5f) &&
                hit.collider.TryGetComponent(out Surface surface))
            {
                sound = surface.Step;
            }
            IslandsGame.Instance.Sound.Play(sound, transform.position, 0.35f, Random.Range(0.9f, 1.1f));
        }

        /// <summary>Standing on the deck makes the player its child, so both move as one.</summary>
        private void RideWhatIsUnderfoot()
        {
            if (!Grounded) return;
            Ship ship = null;
            if (Probe.Ground(transform.position, transform, out RaycastHit hit, 0.3f, 0.5f))
                ship = hit.collider.GetComponentInParent<Ship>();

            Transform parent = ship != null ? ship.transform : null;
            if (transform.parent != parent) transform.SetParent(parent, true);

            // Only natural ground counts: a gangplank may be gone by the time it is needed.
            if (ship == null && Time.time >= _nextDryCheck && transform.position.y > 0.2f && hit.collider != null &&
                hit.collider.TryGetComponent(out Surface _))
            {
                _nextDryCheck = Time.time + 0.5f;
                _dryPlace = transform.position;
            }
        }

        public void Begin(IActivity activity)
        {
            Activity?.Cancel(this);
            Activity = activity;
            Speed = 0f;
        }

        public void End() => Activity = null;

        /// <summary>Plays a short one-off clip that walking does not interrupt.</summary>
        public void Act(string clip, float seconds = 0.45f)
        {
            Anim.Forget();
            Anim.Play(clip);
            _actionUntil = Time.time + seconds;
        }

        public void Teleport(Vector3 position)
        {
            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            transform.position = position;
            controller.enabled = wasEnabled;
            _vertical = 0f;
        }

        public void Face(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f) model.rotation = Quaternion.LookRotation(direction);
        }

        /// <summary>There is no swimming: a splash, and back to the last dry place.</summary>
        public void FallInWater()
        {
            var game = IslandsGame.Instance;
            Vector3 at = new Vector3(transform.position.x, 0.1f, transform.position.z);
            game.Effects.Burst(Fx.Splash, at, 10, 2.5f, 0.3f, 0.7f);
            game.Sound.Play(Sfx.Splash, at);
            game.Journal.Log("Fell in the water", LogColor.Yellow);
            game.Hud.Say("Brr! Back to dry land.");

            Activity?.Cancel(this);
            // Falling overboard puts the player back on deck.
            Ship ship = game.Ship;
            if (transform.parent == ship.transform) Teleport(ship.DeckSpot.position);
            else
            {
                transform.SetParent(null, true);
                Teleport(_dryPlace);
            }
        }

        public void PickUp(Carryable item)
        {
            if (Held != null) return;
            Held = item;
            item.AttachTo(hands);
            Act("pick-up", 0.33f);
            IslandsGame.Instance.Sound.Play(Sfx.Thud, transform.position, 0.3f, 1.6f);
        }

        /// <summary>Takes the item out of the player's hands for something else to place.</summary>
        public Carryable Release()
        {
            Carryable item = Held;
            Held = null;
            return item;
        }

        public void PutDown()
        {
            if (Held == null) return;
            Vector3 ahead = transform.position + Facing * 0.85f;
            // A wall in the way: put it at the feet instead.
            if (Probe.Cast(transform.position + Vector3.up * 0.6f, Facing, 0.95f, 0f, transform, out _)) ahead = transform.position;
            Release().PlaceAt(ahead + Vector3.up * 0.6f);
            Act("pick-up", 0.33f);
        }

        public void Throw()
        {
            if (Held == null) return;
            Carryable item = Release();
            item.Launch(transform.position + Facing * 0.8f + Vector3.up * 1.1f, Facing * 8f + Vector3.up * 3.5f);
            Act("interact-right");
            IslandsGame.Instance.Sound.Play(Sfx.Whoosh, transform.position, 0.6f);
        }

        /// <summary>Already lying in bed, for the title screen.</summary>
        public void StartInBed(Bed bed)
        {
            LetGo();
            transform.position = bed.LiePosition;
            model.rotation = bed.LieRotation;
            Anim.Forget();
            Anim.HoldEnd(LyingClip, 0f);
        }

        /// <summary>Climbs onto the bed, sits down on it and leans back until lying.</summary>
        public IEnumerator LieDown(Bed bed)
        {
            LetGo();
            Vector3 from = transform.position;
            Quaternion facing = model.rotation;
            Anim.Forget();
            Anim.Play("sit", 0.4f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
            {
                float eased = Mathf.SmoothStep(0f, 1f, t);
                transform.position = Vector3.Lerp(from, bed.LiePosition, eased) + Vector3.up * (Mathf.Sin(eased * Mathf.PI) * 0.35f);
                model.rotation = Quaternion.Slerp(facing, bed.LieRotation, eased);
                yield return null;
            }
            transform.position = bed.LiePosition;
            model.rotation = bed.LieRotation;
            yield return new WaitForSeconds(0.45f);
            Anim.HoldEnd(LyingClip, 1.1f);
            yield return new WaitForSeconds(1.1f);
        }

        /// <summary>From lying to sitting on the bed. StandUp follows.</summary>
        public void SitUp() => Anim.Play("sit", 0.7f);

        // Hands, wheel, cannon or ship: nothing holds the player any more.
        private void LetGo()
        {
            Activity?.Cancel(this);
            if (Held != null) PutDown();
            controller.enabled = false;
            Grounded = false;
            transform.SetParent(null, true);
        }

        public void StandUp(Bed bed)
        {
            transform.position = bed.StandPosition;
            Face(bed.StandPosition - bed.LiePosition);
            controller.enabled = true;
            _dryPlace = bed.StandPosition;
            _vertical = 0f;
            Anim.Play("idle", 0.5f);
            _actionUntil = Time.time + 0.6f;
        }

        /// <summary>Each day the player wakes as someone else.</summary>
        public void SetCharacter(int index)
        {
            _character = index % characters.Length;
            for (int i = 0; i < characters.Length; i++) characters[i].gameObject.SetActive(i == _character);
        }

        public void ShowModel(bool visible) => model.gameObject.SetActive(visible);

        // Walking into something light rolls it: snowballs, coconuts, pumpkins.
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.moveDirection.y < -0.3f || Speed < 0.1f) return;
            var item = hit.collider.GetComponentInParent<Carryable>();
            if (item != null && item != Held) item.Push(new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z) * (Speed * 0.7f));
        }
    }
}
