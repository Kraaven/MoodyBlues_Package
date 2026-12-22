using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// One skeleton: a pile of bones until disturbed, then a chaser with a readable wind-up. While
    /// asleep, resting or down its Animator is off, which costs nothing to record.
    /// </summary>
    public sealed class Skeleton : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private CharacterController body;
        [SerializeField] private string displayName = "Skeleton";
        [SerializeField] private int health = 1;
        [SerializeField] private int damage = 1;
        [SerializeField] private float speed = 3f;
        [SerializeField] private bool runs;
        [Tooltip("Stands ready from the start instead of lying in a pile.")]
        [SerializeField] private bool startsStanding;

        [Header("Timing")]
        [SerializeField] private float wakeSeconds = 1.6f;
        [SerializeField] private float windUpSeconds = 0.5f;
        [SerializeField] private float recoverSeconds = 0.8f;
        [SerializeField] private float attackRange = 1.7f;

        private enum State { Asleep, Waking, Chasing, WindingUp, Recovering, Hurt, Resting, Down, Falling }

        private IDungeonWorld _world;
        private State _state;
        private float _time;
        private float _pop;
        private float _hitStop;
        private float _resumeSpeed = 1f;
        private float _fallSpeed;
        private bool _moving;
        private Vector3 _push;
        private EffectPool.Handle _warning;

        public string DisplayName => displayName;

        /// <summary>Seconds since it last had a way to the player, kept by the director.</summary>
        public float LostTime { get; set; }

        /// <summary>Counts against the limit of skeletons awake at once.</summary>
        public bool IsAwake => _state >= State.Waking && _state <= State.Hurt;

        /// <summary>Asleep or resting: disturbing it would wake it.</summary>
        public bool CanWake => _state == State.Asleep || _state == State.Resting;

        public void Bind(IDungeonWorld world)
        {
            _world = world;
            body.enabled = false;
            animator.enabled = true;
            animator.Play(startsStanding ? Clips.CombatIdle : Clips.Pile, 0, 0f);
            animator.Update(0f);
            animator.enabled = false;
            _state = startsStanding ? State.Resting : State.Asleep;
        }

        public void Wake()
        {
            if (!CanWake) return;

            bool fromPile = _state == State.Asleep;
            animator.enabled = true;
            body.enabled = true;
            LostTime = 0f;
            _moving = false;
            Enter(fromPile ? State.Waking : State.Chasing);
            Clips.Play(animator, fromPile ? Clips.Awaken : Clips.CombatIdle, fromPile ? 1.2f : 1f);
        }

        /// <summary>Gives up the chase.</summary>
        public void Rest()
        {
            if (!IsAwake) return;
            StopAttack();
            Enter(State.Resting);
            Clips.Play(animator, Clips.CombatIdle);
        }

        /// <summary>False if it is still asleep or already beaten.</summary>
        public bool TakeHit(int amount, Vector3 from)
        {
            if (_state == State.Asleep || _state == State.Down || _state == State.Falling) return false;

            StopAttack();
            animator.enabled = true;
            body.enabled = true;
            health -= amount;
            _pop = 0.16f;
            _push = Flat.Offset(from, transform.position).normalized * 7f;
            _world.Effects.Stars(transform.position + Vector3.up * 1.2f, 5, 0.4f);

            if (health <= 0)
            {
                Enter(State.Down);
                Clips.Play(animator, Clips.SkeletonDeath);
                _world.Audio.Play(Sound.Clatter);
            }
            else
            {
                Enter(State.Hurt);
                Clips.Play(animator, Clips.Hit, 1.3f);
            }

            HitStop(0.05f);
            return true;
        }

        public bool IsDown => _state == State.Down;

        /// <summary>The floor under it has gone.</summary>
        public void Drop()
        {
            if (_state == State.Falling) return;

            StopAttack();
            body.enabled = false;
            animator.enabled = false;
            _fallSpeed = 0f;
            _hitStop = 0f;
            Enter(State.Falling);
        }

        /// <param name="waypoint">Where to head next on the way to the player.</param>
        /// <param name="direct">True when the player is close enough to be attacked without a detour.</param>
        public void Tick(float dt, Vector3 waypoint, bool direct)
        {
            if (_hitStop > 0f)
            {
                _hitStop -= dt;
                if (_hitStop <= 0f) animator.speed = _resumeSpeed;
                return;
            }

            _time += dt;
            TickPop(dt);

            switch (_state)
            {
                case State.Waking:
                    if (_time >= wakeSeconds) StartChase();
                    break;
                case State.Chasing:
                    TickChase(dt, waypoint, direct);
                    break;
                case State.WindingUp:
                    if (_time >= windUpSeconds) Swing();
                    break;
                case State.Recovering:
                    if (_time >= recoverSeconds) StartChase();
                    break;
                case State.Hurt:
                    Move(_push, dt);
                    if (_time >= 0.35f) StartChase();
                    break;
                case State.Resting:
                    if (_time >= 0.4f) animator.enabled = false;
                    break;
                case State.Down:
                    if (body.enabled) Move(_push, dt);
                    if (_time < 0.25f) break;
                    body.enabled = false;
                    if (_time >= 2f) animator.enabled = false;
                    break;
                case State.Falling:
                    _fallSpeed += 22f * dt;
                    transform.position += Vector3.down * (_fallSpeed * dt);
                    transform.Rotate(70f * dt, 0f, 50f * dt, Space.World);
                    if (_time >= 1.1f) gameObject.SetActive(false);
                    break;
            }

            _push = Vector3.MoveTowards(_push, Vector3.zero, 30f * dt);
        }

        private void StartChase()
        {
            _moving = false;
            Enter(State.Chasing);
            Clips.Play(animator, Clips.CombatIdle);
        }

        private void TickChase(float dt, Vector3 waypoint, bool direct)
        {
            Vector3 offset = Flat.Offset(transform.position, waypoint);
            float distance = offset.magnitude;

            if (direct && distance <= attackRange && _world.Player.IsAlive)
            {
                StartAttack(offset);
                return;
            }

            bool moving = distance > (direct ? attackRange * 0.8f : 0.2f) && _world.Player.IsAlive;
            if (moving != _moving)
            {
                _moving = moving;
                Clips.Play(animator, moving ? (runs ? Clips.Run : Clips.SkeletonWalk) : Clips.CombatIdle);
            }
            if (!moving) return;

            Vector3 direction = offset / distance;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 540f * dt);
            Move(direction * speed, dt);
        }

        private void StartAttack(Vector3 towards)
        {
            if (towards.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(towards);
            Enter(State.WindingUp);
            Clips.Play(animator, Clips.Chop, 1f);
            // The ring shows where and when, in the replay as well.
            _warning = _world.Effects.Warning(transform.position, windUpSeconds, attackRange * 2f);
        }

        private void Swing()
        {
            Enter(State.Recovering);
            var reach = new Strike(transform.position, transform.forward, attackRange, 70f);
            _world.Audio.Play(Sound.Whoosh, 0.8f, 0.6f);
            if (reach.Covers(_world.Player.transform.position, 0.45f))
            {
                _world.Player.TakeHit(damage, transform.position, displayName);
            }
        }

        private void StopAttack()
        {
            if (_state == State.WindingUp) _world.Effects.Cancel(_warning);
        }

        private void HitStop(float seconds)
        {
            _hitStop = seconds;
            _resumeSpeed = animator.speed;
            animator.speed = 0f;
        }

        // A quick swell stands in for a flash, which a replay could not show.
        private void TickPop(float dt)
        {
            if (_pop <= 0f) return;
            _pop = Mathf.Max(0f, _pop - dt);
            transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(_pop / 0.16f * Mathf.PI));
        }

        private void Enter(State state)
        {
            _state = state;
            _time = 0f;
        }

        private void Move(Vector3 velocity, float dt)
        {
            Vector3 step = velocity * dt;
            step.y = DungeonMetrics.FloorY - transform.position.y;
            body.Move(step);
        }
    }
}
