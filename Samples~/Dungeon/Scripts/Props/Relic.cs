using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// The relic: a large diamond. It turns above its chest until taken, then rides on the player's
    /// back: the change of parent is recorded, so the replay shows it carried home.
    /// </summary>
    public sealed class Relic : DungeonProp
    {
        [SerializeField] private float spinSpeed = 60f;
        [SerializeField] private float bobHeight = 0.12f;
        [SerializeField] private Vector3 carriedPosition = new Vector3(0f, 0.25f, -0.55f);
        [SerializeField] private Vector3 carriedRotation = new Vector3(-12f, 0f, 0f);
        [SerializeField] private float carriedScale = 0.7f;

        private float _restHeight;
        private float _clock;
        private bool _carried;

        public override string Prompt => _carried ? null : "E  Take the diamond";

        // The chest under it is solid, so the player cannot get as close as to other things.
        public override float Reach => 2.8f;

        public override void Bind(IDungeonWorld world)
        {
            base.Bind(world);
            _restHeight = DungeonMetrics.RelicHeight;
        }

        public override void Interact() => World.TakeRelic(this);

        public void Attach(Transform socket)
        {
            _carried = true;
            transform.SetParent(socket, false);
            transform.localPosition = carriedPosition;
            transform.localRotation = Quaternion.Euler(carriedRotation);
            // Bones may be scaled by the model's import, so the size is set in world terms.
            transform.localScale = Vector3.one * (carriedScale / socket.lossyScale.x);
        }

        public override void Tick(float dt)
        {
            if (_carried) return;

            _clock += dt;
            Vector3 position = transform.position;
            position.y = _restHeight + Mathf.Sin(_clock * 2f) * bobHeight;
            transform.position = position;
            transform.Rotate(0f, spinSpeed * dt, 0f, Space.World);
        }
    }
}
