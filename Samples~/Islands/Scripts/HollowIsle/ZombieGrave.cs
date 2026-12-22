using System.Collections;
using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>Dig three times and someone climbs out, disapproves and goes back to bed.</summary>
    public sealed class ZombieGrave : Interactable
    {
        private const int Digs = 3;

        [SerializeField] private Transform zombie;
        [SerializeField] private CharacterAnim anim;
        [SerializeField] private Transform mound;

        private int _dug;
        private bool _busy;

        public override int Priority => 1;

        public override string Prompt(IslanderPlayer player) =>
            !_busy && player.Held != null && player.Held.Kind == CarryKind.Shovel ? "Dig the grave" : null;

        public override void Use(IslanderPlayer player)
        {
            var game = IslandsGame.Instance;
            _dug++;
            player.Face(transform.position - player.transform.position);
            player.Act("interact-right", 0.5f);
            game.Effects.Burst(Fx.Sand, transform.position + Vector3.up * 0.2f, 7, 2.2f, 0.22f, 0.7f);
            game.Sound.Play(Sfx.StepGrass, transform.position, 1f, 0.6f);
            mound.localScale = new Vector3(1f, 1f - 0.25f * _dug, 1f);
            if (_dug >= Digs) StartCoroutine(Rise());
        }

        private IEnumerator Rise()
        {
            var game = IslandsGame.Instance;
            _busy = true;
            game.Journal.Did("Disturbed a sleeper", LogColor.Green);
            zombie.gameObject.SetActive(true);
            anim.Forget();
            anim.Play("idle", 0f);
            game.Sound.Play(Sfx.Creak, transform.position);

            Vector3 up = zombie.localPosition;
            Vector3 down = up + Vector3.down * 1.4f;
            yield return Move(down, up, 1.4f);

            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                zombie.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 2.6f) * 70f, 0f);
                yield return null;
            }
            Vector3 toPlayer = game.Player.transform.position - zombie.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.01f) zombie.rotation = Quaternion.LookRotation(toPlayer);
            anim.Play("emote-no");
            game.Hud.Say("\"No.\"");
            yield return new WaitForSeconds(1.4f);
            anim.Play("die", 0.3f);
            yield return new WaitForSeconds(1f);
            yield return Move(up, down, 1.6f);

            zombie.localPosition = up;
            zombie.localRotation = Quaternion.identity;
            zombie.gameObject.SetActive(false);
            mound.localScale = Vector3.one;
            _dug = 0;
            _busy = false;
        }

        private IEnumerator Move(Vector3 from, Vector3 to, float seconds)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                zombie.localPosition = Vector3.Lerp(from, to, t);
                yield return null;
            }
            zombie.localPosition = to;
        }
    }
}
