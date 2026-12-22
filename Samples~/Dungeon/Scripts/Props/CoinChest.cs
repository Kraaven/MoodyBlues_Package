using MoodyBlues;
using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>A chest of coins with one heart inside.</summary>
    public sealed class CoinChest : DungeonProp
    {
        [SerializeField] private Transform lid;
        [SerializeField] private float openAngle = -105f;
        [SerializeField] private float openSeconds = 0.4f;
        [SerializeField] private int coins = 10;

        private Quaternion _closed;
        private float _open;
        private bool _opened;

        public override string Prompt => _opened ? null : "E  Open the chest";

        public override void Bind(IDungeonWorld world)
        {
            base.Bind(world);
            _closed = lid.localRotation;
        }

        public override void Interact()
        {
            if (_opened) return;
            _opened = true;

            World.Player.PlayGesture(Clips.Interact, 0.6f);
            World.Player.Heal(1);
            World.CollectCoins(coins);
            World.Audio.Play(Sound.Door, 1.6f);
            World.Effects.Heart(transform.position + Vector3.up * 1.4f);
            World.Effects.Stars(transform.position + Vector3.up, 8, 0.35f);
            MoodyBluesLog.Info($"Chest opened: {coins} coins and a heart", LogColor.Green);
        }

        public override void Tick(float dt)
        {
            if (!_opened || _open >= 1f) return;
            _open = Mathf.Min(1f, _open + dt / openSeconds);
            // Around the chest's own x axis, whatever axes the imported lid happens to have.
            Vector3 hinge = lid.parent.InverseTransformDirection(transform.right);
            lid.localRotation = Quaternion.AngleAxis(openAngle * _open, hinge) * _closed;
        }
    }
}
