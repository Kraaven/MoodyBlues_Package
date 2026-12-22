using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>
    /// A present under the tree. The lid jumps off and something is inside; the box can then be
    /// carried like anything else.
    /// </summary>
    public sealed class Present : Interactable
    {
        private enum Gift { Gingerbread, Coin, Penguin }

        [SerializeField] private Gift gift;
        [SerializeField] private Transform lid;
        [SerializeField] private Carryable box;
        [SerializeField] private Carryable gingerbread;
        [SerializeField] private Critter penguin;
        [SerializeField] private Coin coin;

        private Vector3 _lidVelocity;
        private float _lidTime;

        public override string Prompt(IslanderPlayer player) => player.Held == null ? "Open the present" : null;

        public override void Use(IslanderPlayer player)
        {
            var game = IslandsGame.Instance;
            Vector3 top = transform.position + Vector3.up * 0.7f;
            player.Face(transform.position - player.transform.position);
            player.Act("interact-right");
            _lidVelocity = new Vector3(Random.Range(-1f, 1f), 4.5f, Random.Range(-1f, 1f));
            _lidTime = 1f;
            game.Sound.Play(Sfx.Pop, top);
            game.Effects.Burst(Fx.Star, top, 7, 2f, 0.2f, 0.7f, 4f);
            game.Journal.Did("Opened a present", LogColor.Green);

            if (gift == Gift.Gingerbread)
            {
                Instantiate(gingerbread, top, Quaternion.identity).Launch(top, Vector3.up * 3f);
                game.Hud.Say("A gingerbread man!");
            }
            else if (gift == Gift.Penguin)
            {
                Instantiate(penguin, top, Quaternion.identity);
                game.Hud.Say("A very small penguin. It likes you.");
            }
            else
            {
                coin.transform.position = top + Vector3.up * 0.5f;
                coin.gameObject.SetActive(true);
                game.Hud.Say("A coin!");
            }

            box.enabled = true;
            enabled = false; // No longer a present to open. The lid still flies: coroutines run on.
            StartCoroutine(FlyLid());
        }

        private System.Collections.IEnumerator FlyLid()
        {
            while (_lidTime > 0f)
            {
                float step = Time.deltaTime;
                _lidTime -= step;
                _lidVelocity.y -= 12f * step;
                lid.position += _lidVelocity * step;
                lid.Rotate(300f * step, 0f, 140f * step, Space.World);
                yield return null;
            }
            lid.gameObject.SetActive(false);
        }
    }
}
