using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>A coin that turns while the player is near and is collected by walking over it.</summary>
    public sealed class Coin : DungeonProp
    {
        [SerializeField] private float spinSpeed = 120f;
        [SerializeField] private float spinRange = 12f;
        [SerializeField] private float pickupRange = 1.1f;

        public override void Tick(float dt)
        {
            float distance = Flat.Distance(World.Player.transform.position, transform.position);
            if (distance < spinRange) transform.Rotate(0f, spinSpeed * dt, 0f, Space.World);
            if (distance > pickupRange || !World.Player.IsAlive) return;

            World.CollectCoins(1);
            World.Effects.Stars(transform.position, 3, 0.2f);
            gameObject.SetActive(false);
        }
    }
}
