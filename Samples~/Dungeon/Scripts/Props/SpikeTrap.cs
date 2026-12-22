using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// Floor spikes on a fixed rhythm: down, a short warning with the tips showing, then up. They can
    /// always be passed with timing, so they never block the way to the relic.
    /// </summary>
    public sealed class SpikeTrap : DungeonProp
    {
        [Tooltip("The spikes, authored in their raised position.")]
        [SerializeField] private Transform spikes;
        [Tooltip("How far down they hide, in metres.")]
        [SerializeField] private float travel = 2f;
        [SerializeField] private float warningPeek = 0.2f;
        [SerializeField] private float downSeconds = 2f;
        [SerializeField] private float warningSeconds = 0.4f;
        [SerializeField] private float upSeconds = 1f;
        [SerializeField] private float halfWidth = 1.35f;

        private Vector3 _raised;
        private Vector3 _down;
        private float _depth;
        private float _clock;

        public override void Bind(IDungeonWorld world)
        {
            base.Bind(world);
            _raised = spikes.localPosition;
            // One metre downwards, in the space the spikes are positioned in.
            _down = spikes.parent.InverseTransformVector(Vector3.down);
            _depth = travel;
            // Traps start out of step with each other, but the same way in every run of a seed.
            _clock = Mathf.Abs(transform.position.x * 0.37f + transform.position.z * 0.19f);
            Apply();
        }

        public override void Tick(float dt)
        {
            _clock += dt;
            float t = _clock % (downSeconds + warningSeconds + upSeconds);
            bool up = t >= downSeconds + warningSeconds;
            float target = up ? 0f : t >= downSeconds ? travel - warningPeek : travel;
            _depth = Mathf.MoveTowards(_depth, target, dt * travel * 10f);
            Apply();

            if (!up || _depth > travel * 0.4f) return;

            Vector3 offset = World.Player.transform.position - transform.position;
            if (Mathf.Abs(offset.x) < halfWidth && Mathf.Abs(offset.z) < halfWidth && Mathf.Abs(offset.y) < 1f)
            {
                World.Player.TakeHit(1, World.Player.transform.position - World.Player.transform.forward, "spikes");
            }
        }

        private void Apply() => spikes.localPosition = _raised + _down * _depth;
    }
}
