using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    public enum Temper { Wander, Graze, Flee, Slide, Perch, Nap, Follow }

    /// <summary>
    /// Every animal. What it does on its own depends on its temper; all of them can be petted.
    /// Nothing happens while the player is far away.
    /// </summary>
    public sealed class Critter : Interactable
    {
        [SerializeField] private Temper temper;
        [SerializeField] private string displayName = "animal";
        [SerializeField] private CharacterAnim anim;
        [SerializeField] private Sleeper sleeper;
        [SerializeField] private float roam = 3f;

        private Vector3 _home, _goal, _slide;
        private Quaternion _homeRotation;
        private float _until, _scared, _calm, _hidden;
        private bool _moving, _riding;

        public override int Priority => 0;

        private void Start()
        {
            _home = _goal = transform.position;
            _homeRotation = transform.rotation;
            if (temper == Temper.Follow) Land();
        }

        public override string Prompt(IslanderPlayer player)
        {
            if (player.Held != null || _riding || _hidden > 0f || temper == Temper.Flee || temper == Temper.Slide) return null;
            return "Pet the " + displayName;
        }

        public override void Use(IslanderPlayer player)
        {
            var game = IslandsGame.Instance;
            player.Face(transform.position - player.transform.position);
            player.Act("interact-right");
            LookAt(player.transform.position, 1f);
            anim.Forget();
            anim.Play(temper == Temper.Nap ? "positive" : "dance");
            _moving = false;
            _until = Time.time + 2.5f;
            game.Effects.Emit(Fx.Heart, transform.position + Vector3.up, Vector3.up * 0.6f, 0.2f, 0.45f, 1.2f);
            game.Sound.Play(Sfx.Pet, transform.position);
            game.Journal.Did("Petted the " + displayName);
        }

        private void Update()
        {
            if (!sleeper.Near && !_riding && temper != Temper.Follow) return;
            var player = IslandsGame.Instance.Player;
            float distance = Vector3.Distance(player.transform.position, transform.position);

            switch (temper)
            {
                case Temper.Flee: Flee(player, distance); break;
                case Temper.Slide: Slide(player, distance); break;
                case Temper.Perch: Perch(player, distance); break;
                case Temper.Follow: FollowPlayer(player, distance); break;
                case Temper.Nap: if (Time.time >= _until) anim.Play("sleep"); break;
                default: Potter(); break;
            }
        }

        // Stand about, look around, stroll somewhere close.
        private void Potter()
        {
            if (_moving)
            {
                _moving = Step(_goal, 0.9f);
                anim.Play("walk");
                if (!_moving) _until = Time.time + Random.Range(2f, 6f);
                return;
            }
            if (Time.time < _until) return;

            float choice = Random.value;
            if (choice < 0.45f)
            {
                Vector2 around = Random.insideUnitCircle * roam;
                _goal = _home + new Vector3(around.x, 0f, around.y);
                _moving = true;
            }
            else
            {
                anim.Play(temper == Temper.Graze ? "eat" : choice < 0.75f ? "look-around" : "idle");
                _until = Time.time + Random.Range(2f, 5f);
            }
        }

        /// <summary>One step along the ground; false once there or when the way is water or a cliff.</summary>
        private bool Step(Vector3 goal, float speed)
        {
            Vector3 to = goal - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.05f) return false;
            Vector3 next = transform.position + to.normalized * (speed * Time.deltaTime);
            if (!Probe.Ground(next, transform, out RaycastHit hit, 0.8f, 1.6f) || hit.point.y < 0.15f) return false;
            next.y = hit.point.y;
            transform.position = next;
            LookAt(goal, 10f * Time.deltaTime);
            return true;
        }

        private void LookAt(Vector3 point, float amount)
        {
            Vector3 to = point - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), amount);
        }

        // Runs from the player, and after a while digs itself into the sand.
        private void Flee(IslanderPlayer player, float distance)
        {
            if (_hidden > 0f)
            {
                _hidden -= Time.deltaTime;
                if (_hidden > 0f || distance < 6f)
                {
                    if (_hidden <= 0f) _hidden = 1f; // Not while anyone is watching.
                    return;
                }
                transform.position += Vector3.up * 0.6f;
                _scared = 0f;
                return;
            }

            if (distance > 4.5f)
            {
                _scared = Mathf.Max(0f, _scared - Time.deltaTime);
                anim.Play("idle");
                return;
            }

            _scared += Time.deltaTime;
            Vector3 away = transform.position - player.transform.position;
            away.y = 0f;
            anim.Play(_scared > 3.5f ? "dig" : "run");
            if (_scared > 3.5f)
            {
                if (_scared > 4.5f)
                {
                    var game = IslandsGame.Instance;
                    game.Effects.Burst(Fx.Sand, transform.position, 8, 2f, 0.2f, 0.7f);
                    game.Journal.Did("Chased the crab into the sand");
                    transform.position += Vector3.down * 0.6f;
                    _hidden = 10f;
                }
                return;
            }
            // Cornered against the water: try sideways.
            if (!Step(transform.position + away.normalized * 2f, 4f))
                Step(transform.position + Vector3.Cross(Vector3.up, away.normalized) * 2f, 4f);
        }

        // A nudge sends it sliding across the ice, bouncing off the pond's edge.
        private void Slide(IslanderPlayer player, float distance)
        {
            if (distance < 1.1f)
            {
                Vector3 away = transform.position - player.transform.position;
                away.y = 0f;
                if (_slide.sqrMagnitude < 1f)
                {
                    IslandsGame.Instance.Sound.Play(Sfx.Whoosh, transform.position, 0.6f, 1.5f);
                    IslandsGame.Instance.Journal.Did("Slid a penguin across the pond");
                }
                _slide = away.normalized * (3.5f + player.Speed * 0.5f);
            }

            if (_slide.sqrMagnitude < 0.04f)
            {
                anim.Play("idle");
                return;
            }
            anim.Play("jump");
            Vector3 next = transform.position + _slide * Time.deltaTime;
            Vector3 fromHome = next - _home;
            fromHome.y = 0f;
            if (fromHome.magnitude > roam) _slide = Vector3.Reflect(_slide, -fromHome.normalized);
            else transform.position = next;
            transform.Rotate(0f, _slide.magnitude * 90f * Time.deltaTime, 0f);
            _slide = Vector3.MoveTowards(_slide, Vector3.zero, 2f * Time.deltaTime);
        }

        // Approach slowly and it hops onto your shoulder.
        private void Perch(IslanderPlayer player, float distance)
        {
            var game = IslandsGame.Instance;
            if (_riding)
            {
                anim.Play("idle");
                // It will not be fired from a cannon or slept on.
                if (player.Activity is CannonFlight || game.Phase == GamePhase.FallingAsleep)
                {
                    _riding = false;
                    transform.SetParent(null, true);
                    transform.SetPositionAndRotation(_home, _homeRotation);
                }
                return;
            }

            if (distance > 2.2f)
            {
                _calm = 0f;
                anim.Play("idle");
                return;
            }
            if (player.Speed > 4f)
            {
                _calm = 0f;
                anim.Play("scared");
                return;
            }

            anim.Play("look-around");
            _calm += Time.deltaTime;
            if (_calm < 1.5f) return;
            _riding = true;
            transform.SetParent(player.Shoulder, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            game.Sound.Play(Sfx.Pet, transform.position, 1f, 1.4f);
            game.Journal.Did("Made friends with the parrot", LogColor.Green);
        }

        // The tiny penguin keeps close behind, hopping aboard if need be.
        private void FollowPlayer(IslanderPlayer player, float distance)
        {
            if (Time.time < _until) return;
            bool aboard = player.transform.parent != null;
            if (aboard || distance > 9f)
            {
                if (distance < 2f && transform.parent == player.transform.parent) { anim.Play("idle"); return; }
                if (player.Grounded || aboard) Land();
                return;
            }
            if (transform.parent != null) transform.SetParent(null, true);
            if (distance < 1.5f)
            {
                anim.Play("idle");
                return;
            }
            anim.Play("walk");
            Step(player.transform.position, Mathf.Min(6.5f, distance * 1.6f));
        }

        private void Land()
        {
            var player = IslandsGame.Instance.Player;
            Transform deck = player.transform.parent;
            if (deck != null && player.Activity != null) deck = IslandsGame.Instance.Ship.transform;
            transform.SetParent(deck, true);
            Vector3 beside = player.transform.position - player.Facing * 0.9f;
            if (Probe.Ground(beside, transform, out RaycastHit hit, 1f, 2f)) beside.y = hit.point.y;
            else beside = player.transform.position;
            transform.position = beside;
        }
    }
}
