using MoodyBlues;
using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>A door that swings away from whoever approaches, and stays open.</summary>
    public sealed class Door : DungeonProp
    {
        [SerializeField] private Transform panel;
        [SerializeField] private float openAngle = 100f;
        [SerializeField] private float openSeconds = 0.35f;
        [SerializeField] private float range = 2f;

        private Quaternion _closed;
        private float _angle;
        private float _open;
        private bool _opening;

        public override void Bind(IDungeonWorld world)
        {
            base.Bind(world);
            _closed = panel.localRotation;
        }

        public override void Tick(float dt)
        {
            if (!_opening)
            {
                Vector3 visitor = World.Player.transform.position;
                if (Flat.Distance(visitor, transform.position) > range &&
                    !World.Skeletons.TryFindAwake(transform.position, range, out visitor))
                {
                    return;
                }

                _opening = true;
                _angle = transform.InverseTransformPoint(visitor).z >= 0f ? openAngle : -openAngle;
                World.Audio.Play(Sound.Door, Random.Range(0.9f, 1.1f));
                MoodyBluesLog.Info("Door opened");
            }

            if (_open >= 1f) return;
            _open = Mathf.Min(1f, _open + dt / openSeconds);
            Vector3 hinge = panel.parent.InverseTransformDirection(Vector3.up);
            panel.localRotation = Quaternion.AngleAxis(_angle * Mathf.SmoothStep(0f, 1f, _open), hinge) * _closed;
        }
    }
}
