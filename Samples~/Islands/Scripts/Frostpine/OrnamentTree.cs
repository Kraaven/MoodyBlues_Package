using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>The big tree. Hang all the ornaments and it lights up.</summary>
    public sealed class OrnamentTree : Interactable
    {
        [SerializeField] private Transform[] hooks;
        [SerializeField] private GameObject bare;
        [SerializeField] private GameObject decorated;
        [SerializeField] private Beacon beacon;

        private int _hung;

        public override int Priority => 1;

        public override string Prompt(IslanderPlayer player) =>
            _hung < hooks.Length && player.Held != null && player.Held.Kind == CarryKind.Ornament
                ? "Hang the " + player.Held.DisplayName + " on the tree"
                : null;

        public override void Use(IslanderPlayer player)
        {
            var game = IslandsGame.Instance;
            Transform hook = hooks[_hung++];
            Carryable ornament = player.Release();
            ornament.RestOn(hook, hook.position, hook.rotation);
            ornament.enabled = false; // It belongs to the tree now.
            player.Act("interact-right");
            game.Sound.Play(Sfx.Pet, hook.position);
            game.Effects.Burst(Fx.Star, hook.position, 6, 1.5f, 0.2f, 0.7f, 2f);
            game.Journal.Log("Hung an ornament", LogColor.Gray);
            if (_hung < hooks.Length) return;

            bare.SetActive(false);
            decorated.SetActive(true);
            // The ornaments stay visible on the new tree.
            game.Journal.Did("Lit the tree", LogColor.Green);
            game.Effects.Burst(Fx.Snow, transform.position + Vector3.up * 6f, 24, 4f, 0.3f, 1.8f, 3f);
            beacon.Light();
        }
    }
}
