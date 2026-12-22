using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>Bring three snowballs here to build a snowman, then give it its hat.</summary>
    public sealed class SnowmanSpot : Interactable
    {
        private const float CatchRadius = 1.4f;

        [SerializeField] private GameObject mark;
        [SerializeField] private GameObject[] balls;
        [SerializeField] private GameObject snowman;
        [SerializeField] private Transform hatPlace;

        private int _count;
        private float _nextCheck;
        private bool _hatted;

        public override int Priority => 1;

        public override string Prompt(IslanderPlayer player) =>
            _count == balls.Length && !_hatted && player.Held != null && player.Held.Kind == CarryKind.Hat
                ? "Give the snowman a hat"
                : null;

        public override void Use(IslanderPlayer player)
        {
            _hatted = true;
            Carryable hat = player.Release();
            hat.RestOn(hatPlace, hatPlace.position, hatPlace.rotation);
            hat.enabled = false;
            player.Act("emote-yes", 0.67f);
            var game = IslandsGame.Instance;
            game.Sound.Play(Sfx.Chime, transform.position);
            game.Journal.Did("Dressed the snowman", LogColor.Green);
        }

        private void Update()
        {
            if (_count >= balls.Length || Time.time < _nextCheck) return;
            _nextCheck = Time.time + 0.25f;
            foreach (Snowball ball in Snowball.All)
            {
                if (ball.Item.Held || Vector3.Distance(ball.transform.position, transform.position) > CatchRadius) continue;
                Add(ball);
                return;
            }
        }

        private void Add(Snowball ball)
        {
            Destroy(ball.gameObject);
            var game = IslandsGame.Instance;
            balls[_count++].SetActive(true);
            game.Effects.Burst(Fx.Snow, transform.position + Vector3.up * (0.4f * _count), 8, 2f, 0.2f, 0.7f);
            game.Sound.Play(Sfx.Thud, transform.position);
            if (_count < balls.Length)
            {
                game.Hud.Say(_count == 1 ? "A good start. Two more snowballs." : "One more snowball.");
                return;
            }
            foreach (GameObject part in balls) part.SetActive(false);
            mark.SetActive(false);
            snowman.SetActive(true);
            game.Journal.Did("Built a snowman", LogColor.Green);
        }
    }
}
