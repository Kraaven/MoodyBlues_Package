using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>The player: running, a three-hit combo, a dodge, hearts and the ways a run can end.</summary>
    public sealed class RoguePlayer : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private CharacterController body;
        [SerializeField] private Transform backSocket;

        [Header("Movement")]
        [SerializeField] private float runSpeed = 6.8f;
        [Tooltip("Keeps the feet from sliding at this run speed.")]
        [SerializeField] private float runClipSpeed = 1.2f;
        [SerializeField] private float turnSpeed = 900f;

        [Header("Dodge")]
        [SerializeField] private float dodgeSeconds = 0.38f;
        [SerializeField] private float dodgeSpeed = 10f;
        [SerializeField] private float dodgeSafeSeconds = 0.25f;

        [Header("Attack")]
        [SerializeField] private float attackSeconds = 0.42f;
        [SerializeField] private float attackHitAt = 0.17f;
        [SerializeField] private float attackClipSpeed = 1.8f;
        [SerializeField] private float attackRange = 2.2f;
        [SerializeField] private float attackHalfAngle = 75f;
        [SerializeField] private float autoAimRange = 3f;
        [SerializeField] private float comboWindow = 0.35f;

        [Header("Health")]
        [SerializeField] private int maxHearts = 5;
        [SerializeField] private float safeAfterHit = 1f;

        private enum State { Free, Attacking, Dodging, Staggered, Gesturing, Cheering, Falling, Dead }

        private static readonly int[] Combo = { Clips.SliceHorizontal, Clips.SliceDiagonal, Clips.Stab };

        private IDungeonWorld _world;
        private State _state;
        private float _stateTime;
        private float _stateDuration;
        private float _safeTime;
        private float _hitStop;
        private float _sinceAttack = 10f;
        private float _fallSpeed;
        private int _comboStep;
        private bool _attackQueued;
        private bool _struck;
        private bool _running;
        private Vector3 _push;
        private Vector3 _dodgeDirection;

        public int Hearts { get; private set; }
        public int MaxHearts => maxHearts;
        public bool IsAlive => _state != State.Dead && _state != State.Falling;
        public Transform BackSocket => backSocket;

        /// <summary>Keeps the player within this distance of the centre on both axes. 0 for no limit.</summary>
        public float MovementLimit { get; set; }

        public void Bind(IDungeonWorld world)
        {
            _world = world;
            Hearts = maxHearts;
        }

        /// <summary>Back to full health at a spot, ready for another run.</summary>
        public void Revive(Vector3 position)
        {
            // A CharacterController overrides transform changes while it is enabled.
            body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 180f, 0f));
            body.enabled = true;

            Hearts = maxHearts;
            _safeTime = 0f;
            _hitStop = 0f;
            _push = Vector3.zero;
            _running = false;
            Enter(State.Free, 0f);
            Clips.Play(animator, Clips.Idle);
        }

        /// <param name="move">Desired direction on the ground, length up to 1.</param>
        public void Tick(float dt, Vector2 move, bool attack, bool dodge)
        {
            // Hit stop: a few frames of stillness sell the blow.
            if (_hitStop > 0f)
            {
                _hitStop -= dt;
                if (attack) _attackQueued = true;
                if (_hitStop <= 0f) animator.speed = attackClipSpeed;
                return;
            }

            _stateTime += dt;
            _safeTime -= dt;
            _sinceAttack += dt;

            var direction = new Vector3(move.x, 0f, move.y);
            switch (_state)
            {
                case State.Free:
                    TickFree(dt, direction, attack, dodge);
                    break;
                case State.Attacking:
                    TickAttack(dt, direction, attack, dodge);
                    break;
                case State.Dodging:
                    Move(_dodgeDirection * dodgeSpeed, dt);
                    if (_stateTime >= dodgeSeconds) Recover();
                    break;
                case State.Staggered:
                case State.Gesturing:
                    Move(_push, dt);
                    if (_stateTime >= _stateDuration) Recover();
                    break;
                case State.Falling:
                    _fallSpeed += 25f * dt;
                    transform.position += Vector3.down * (_fallSpeed * dt);
                    transform.Rotate(90f * dt, 140f * dt, 0f, Space.World);
                    if (transform.position.y < -40f) gameObject.SetActive(false);
                    break;
                default:
                    Move(_push, dt);
                    break;
            }

            _push = Vector3.MoveTowards(_push, Vector3.zero, 30f * dt);
        }

        /// <summary>False if the player was dodging, still safe from the last hit, or already down.</summary>
        public bool TakeHit(int damage, Vector3 from, string cause)
        {
            if (!IsAlive || _state == State.Cheering || _safeTime > 0f) return false;

            Hearts = Mathf.Max(0, Hearts - damage);
            _safeTime = safeAfterHit;
            _hitStop = 0f;
            _attackQueued = false;
            _push = Flat.Offset(from, transform.position).normalized * 6f;
            _world.Effects.Stars(transform.position + Vector3.up * 1.4f, 4, 0.3f);

            if (Hearts == 0)
            {
                Enter(State.Dead, 0f);
                Clips.Play(animator, Clips.Death);
            }
            else
            {
                Enter(State.Staggered, 0.28f);
                Clips.Play(animator, Clips.Hit, 1.4f);
            }

            _world.PlayerHurt(cause);
            return true;
        }

        public void Heal(int hearts) => Hearts = Mathf.Min(maxHearts, Hearts + hearts);

        /// <summary>Plays a one-off animation during which the player stands still.</summary>
        public void PlayGesture(int clip, float seconds)
        {
            if (!IsAlive) return;
            _push = Vector3.zero;
            Enter(State.Gesturing, seconds);
            Clips.Play(animator, clip);
        }

        public void Celebrate()
        {
            _push = Vector3.zero;
            Enter(State.Cheering, 0f);
            transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Clips.Play(animator, Clips.Cheer);
        }

        /// <summary>The floor is gone.</summary>
        public void Fall()
        {
            if (!IsAlive) return;
            body.enabled = false;
            _fallSpeed = 0f;
            _hitStop = 0f;
            Enter(State.Falling, 0f);
            Clips.Play(animator, Clips.Falling);
        }

        /// <summary>Freezes the pose briefly after landing a blow.</summary>
        public void HitStop(float seconds)
        {
            _hitStop = seconds;
            animator.speed = 0f;
        }

        private void TickFree(float dt, Vector3 direction, bool attack, bool dodge)
        {
            if (dodge) StartDodge(direction);
            else if (attack) StartAttack(_sinceAttack < comboWindow ? _comboStep + 1 : 0, direction);
            else
            {
                bool running = direction.sqrMagnitude > 0.04f;
                if (running != _running)
                {
                    _running = running;
                    Clips.Play(animator, running ? Clips.Run : Clips.Idle, running ? runClipSpeed : 1f);
                }
                if (running) TurnTowards(direction, dt);
                Move(direction * runSpeed, dt);
            }
        }

        private void TickAttack(float dt, Vector3 direction, bool attack, bool dodge)
        {
            if (dodge)
            {
                StartDodge(direction);
                return;
            }

            if (attack) _attackQueued = true;

            // A short step into the swing.
            Move((_stateTime < attackHitAt ? transform.forward * 2.5f : Vector3.zero) + _push, dt);

            if (!_struck && _stateTime >= attackHitAt)
            {
                _struck = true;
                _world.Strike(new Strike(transform.position, transform.forward, attackRange, attackHalfAngle));
            }

            if (_stateTime < attackSeconds) return;

            _sinceAttack = 0f;
            if (_attackQueued && _comboStep < Combo.Length - 1) StartAttack(_comboStep + 1, direction);
            else Recover();
        }

        private void StartAttack(int step, Vector3 direction)
        {
            _comboStep = step % Combo.Length;
            _attackQueued = false;
            _struck = false;
            _running = false;

            if (_world.Skeletons.TryFindAwake(transform.position, autoAimRange, out Vector3 enemy))
            {
                transform.rotation = Quaternion.LookRotation(Flat.Offset(transform.position, enemy));
            }
            else if (direction.sqrMagnitude > 0.04f)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }

            Enter(State.Attacking, attackSeconds);
            Clips.Play(animator, Combo[_comboStep], attackClipSpeed);
            _world.Audio.Play(Sound.Whoosh, 1f + _comboStep * 0.12f, 0.7f);
        }

        private void StartDodge(Vector3 direction)
        {
            _dodgeDirection = direction.sqrMagnitude > 0.04f ? direction.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(_dodgeDirection);
            _safeTime = Mathf.Max(_safeTime, dodgeSafeSeconds);
            _attackQueued = false;
            _running = false;
            _push = Vector3.zero;
            Enter(State.Dodging, dodgeSeconds);
            Clips.Play(animator, Clips.Dodge, 1.3f);
            _world.Audio.Play(Sound.Whoosh, 0.7f, 0.5f);
            _world.Effects.Dust(transform.position, 3);
        }

        private void Recover()
        {
            _running = false;
            Enter(State.Free, 0f);
            Clips.Play(animator, Clips.Idle);
        }

        private void Enter(State state, float duration)
        {
            _state = state;
            _stateTime = 0f;
            _stateDuration = duration;
        }

        private void TurnTowards(Vector3 direction, float dt)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * dt);
        }

        private void Move(Vector3 velocity, float dt)
        {
            Vector3 position = transform.position;
            Vector3 step = velocity * dt;
            if (MovementLimit > 0f)
            {
                step.x = Mathf.Clamp(position.x + step.x, -MovementLimit, MovementLimit) - position.x;
                step.z = Mathf.Clamp(position.z + step.z, -MovementLimit, MovementLimit) - position.z;
            }
            // The floor is flat, so height is simply held rather than simulated.
            step.y = DungeonMetrics.FloorY - position.y;
            body.Move(step);
        }
    }
}
