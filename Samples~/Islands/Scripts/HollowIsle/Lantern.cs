using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>One of the eight graveyard lanterns, lit from a carried candle.</summary>
    public sealed class Lantern : Interactable
    {
        [SerializeField] private GameObject unlit;
        [SerializeField] private GameObject lit;
        [SerializeField] private CryptDoor crypt;

        private bool _lit;

        public override int Priority => 1;

        public override string Prompt(IslanderPlayer player) =>
            !_lit && player.Held != null && player.Held.Kind == CarryKind.Candle ? "Light the lantern" : null;

        public override void Use(IslanderPlayer player)
        {
            _lit = true;
            player.Face(transform.position - player.transform.position);
            player.Act("interact-right");
            unlit.SetActive(false);
            lit.SetActive(true);
            var game = IslandsGame.Instance;
            game.Sound.Play(Sfx.Pet, transform.position, 1f, 0.8f);
            game.Effects.Burst(Fx.Star, transform.position + Vector3.up, 5, 1.2f, 0.16f, 0.6f, 2f);
            crypt.LanternLit();
        }
    }
}
