using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>A marked spot: three digs with the shovel uncover what is buried.</summary>
    public sealed class DigSpot : Interactable
    {
        private const int Digs = 3;

        [SerializeField] private GameObject marker;
        [SerializeField] private Transform hole;
        [SerializeField] private GameObject reward;
        [SerializeField] private Transform lid;
        [SerializeField] private Beacon beacon;

        private int _dug;
        private float _open;

        public override int Priority => 1;

        public override string Prompt(IslanderPlayer player) =>
            _dug < Digs && player.Held != null && player.Held.Kind == CarryKind.Shovel ? "Dig" : null;

        public override void Use(IslanderPlayer player)
        {
            var game = IslandsGame.Instance;
            _dug++;
            player.Face(transform.position - player.transform.position);
            player.Act("interact-right", 0.5f);
            marker.SetActive(false);
            hole.gameObject.SetActive(true);
            hole.localScale = Vector3.one * (0.3f + 0.25f * _dug);
            game.Effects.Burst(Fx.Sand, transform.position + Vector3.up * 0.2f, 7, 2.2f, 0.22f, 0.7f);
            game.Sound.Play(Sfx.StepSand, transform.position, 1f, 0.6f);
            if (_dug < Digs) return;

            reward.SetActive(true);
            game.Effects.Burst(Fx.Star, transform.position + Vector3.up * 0.6f, 9, 2.5f, 0.25f, 0.9f, 4f);
            game.Sound.Play(Sfx.Chime, transform.position);
            if (beacon != null)
            {
                game.Journal.Did("Found the treasure", LogColor.Green);
                beacon.Light();
            }
            else game.Journal.Did("Dug something up", LogColor.Green);
        }

        private void Update()
        {
            if (lid == null || _dug < Digs || _open >= 1f) return;
            _open = Mathf.MoveTowards(_open, 1f, Time.deltaTime * 0.8f);
            lid.localRotation = Quaternion.Euler(-105f * Mathf.SmoothStep(0f, 1f, _open), 0f, 0f);
        }
    }
}
