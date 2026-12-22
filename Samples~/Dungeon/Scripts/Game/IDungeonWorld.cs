using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// What the player, the skeletons and the props need from the game. It keeps them from knowing
    /// about each other or about DungeonGame itself.
    /// </summary>
    public interface IDungeonWorld
    {
        RoguePlayer Player { get; }
        SkeletonDirector Skeletons { get; }
        EffectPool Effects { get; }
        SynthAudio Audio { get; }

        /// <summary>The player's sword lands.</summary>
        void Strike(in Strike strike);

        void PlayerHurt(string cause);
        void SkeletonBeaten(Skeleton skeleton);
        void CollectCoins(int amount);
        void DropCoin(Vector3 position);
        void TakeRelic(Relic relic);
    }
}
