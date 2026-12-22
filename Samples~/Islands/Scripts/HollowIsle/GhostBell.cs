using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>The bell at the graveyard gate. Ringing it wakes the ghosts; ringing again sends them back.</summary>
    public sealed class GhostBell : Interactable
    {
        [SerializeField] private Ghost[] ghosts;

        private bool _awake;

        public override string Prompt(IslanderPlayer player) => _awake ? "Ring the ghosts to bed" : "Ring the bell";

        public override void Use(IslanderPlayer player)
        {
            _awake = !_awake;
            var game = IslandsGame.Instance;
            player.Act("interact-right");
            game.Sound.Play(Sfx.Bell, transform.position, 1f, 0.6f);
            for (int i = 0; i < ghosts.Length; i++) ghosts[i].SetRisen(_awake, i * 0.35f);
            if (_awake) game.Journal.Did("Woke the ghosts", LogColor.Green);
            else game.Journal.Log("Sent the ghosts back to bed", LogColor.Gray);
        }
    }
}
