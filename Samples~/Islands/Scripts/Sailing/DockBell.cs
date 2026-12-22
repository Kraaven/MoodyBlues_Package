using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>Calls the ship to this dock, so nobody can get stuck on an island.</summary>
    public sealed class DockBell : Interactable
    {
        [SerializeField] private Dock dock;

        public override string Prompt(IslanderPlayer player) => "Ring for the ship";

        public override void Use(IslanderPlayer player)
        {
            var game = IslandsGame.Instance;
            game.Sound.Play(Sfx.Bell, transform.position);
            game.Effects.Burst(Fx.Star, transform.position + Vector3.up * 1.6f, 5, 1.5f, 0.15f, 0.6f, 2f);
            player.Act("interact-right");
            if (game.Ship.Moored == dock)
            {
                game.Hud.Say("The ship is already here.");
                return;
            }
            game.Journal.Log("Rang for the ship", LogColor.Gray);
            game.Ship.Summon(dock);
        }
    }
}
