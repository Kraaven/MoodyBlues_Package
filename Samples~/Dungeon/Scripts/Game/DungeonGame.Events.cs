using MoodyBlues;
using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>What happens during a run, as reported by the player, the skeletons and the props.</summary>
    public sealed partial class DungeonGame
    {
        public void Strike(in Strike strike)
        {
            int hits = skeletons.Strike(strike) + _props.Strike(strike);
            if (hits == 0) return;

            synth.Play(Sound.Hit, Random.Range(0.9f, 1.15f));
            cameraRig.Kick(strike.Forward, 0.18f);
            cameraRig.Shake(0.05f);
            player.HitStop(0.05f);
        }

        public void PlayerHurt(string cause)
        {
            synth.Play(Sound.Hurt);
            cameraRig.Shake(0.25f);
            hud.FlashHurt();
            hud.SetStats(player.Hearts, player.MaxHearts, _stats.Coins, _stats.Seconds);

            if (player.IsAlive && player.Hearts > 0)
            {
                string hearts = player.Hearts == 1 ? "heart" : "hearts";
                MoodyBluesLog.Warning($"Hit by {cause}, {player.Hearts} {hearts} left");
            }
            else
            {
                EndRun(false, $"Defeated by {cause}");
            }
        }

        public void SkeletonBeaten(Skeleton skeleton)
        {
            _stats.SkeletonsBeaten++;
            effects.Dust(skeleton.transform.position, 5);
            MoodyBluesLog.Info($"{skeleton.DisplayName} fell apart");
        }

        public void CollectCoins(int amount)
        {
            _stats.Coins += amount;
            // Coins picked up in quick succession climb in pitch.
            _coinChain = Time.time - _lastCoinTime < 1.2f ? Mathf.Min(_coinChain + 1, 12) : 0;
            _lastCoinTime = Time.time;
            synth.Play(Sound.Coin, 1f + _coinChain * 0.06f);
        }

        public void DropCoin(Vector3 position)
        {
            position.y = DungeonMetrics.CoinHeight;
            int cell = Layout.CellAt(position);
            DungeonPiece coin = spawner.SpawnNow(new SpawnItem
            {
                Kind = PieceKind.Coin,
                Position = position,
                Ring = Mathf.RoundToInt(position.magnitude / DungeonLayout.CellSize),
                OwnerA = cell,
                OwnerB = -1,
            });
            if (collapse.IsRunning) collapse.Hold(coin);
        }

        public void TakeRelic(Relic relic)
        {
            if (Phase != DungeonPhase.Exploring) return;

            relic.Attach(player.BackSocket);
            player.PlayGesture(Clips.PickUp, 0.6f);
            effects.Stars(player.transform.position + Vector3.up * 2f, 12, 0.5f);
            synth.Play(Sound.Chime);
            synth.SetHum(0.5f);
            portal.SetLit(true);
            minimap.RemoveRelic();
            collapse.Begin(Layout, spawner.Pieces);
            trail.Begin(Layout, palette, Layout.Index(Layout.Relic));
            MoodyBluesLog.Info($"Diamond found after {RunStats.Clock(_stats.Seconds)}", LogColor.Violet);
            Enter(DungeonPhase.Returning);
        }
    }
}
