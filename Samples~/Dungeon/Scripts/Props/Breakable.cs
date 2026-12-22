using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>A barrel: one hit, a shower of planks and sometimes a coin.</summary>
    public sealed class Breakable : DungeonProp
    {
        [SerializeField] private float radius = 0.6f;
        [SerializeField, Range(0f, 1f)] private float coinChance = 0.5f;

        public override bool TakeStrike(in Strike strike)
        {
            if (!strike.Covers(transform.position, radius)) return false;

            World.Effects.Planks(transform.position);
            World.Effects.Dust(transform.position, 4);
            World.Audio.Play(Sound.Clatter, 0.7f);
            if (Random.value < coinChance) World.DropCoin(transform.position);
            gameObject.SetActive(false);
            return true;
        }
    }
}
