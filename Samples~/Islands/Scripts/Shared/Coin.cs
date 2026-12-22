using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>One of the thirty hidden coins. Walking into it collects it.</summary>
    public sealed class Coin : MonoBehaviour
    {
        private const float SpinRange = 15f;

        private void Update()
        {
            var game = IslandsGame.Instance;
            Vector3 player = game.Player.transform.position + Vector3.up * 0.7f;
            float distance = Vector3.Distance(player, transform.position);
            // Only coins near enough to be seen spin, so the others record nothing.
            if (distance < SpinRange) transform.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
            if (distance > 1f || game.Phase != GamePhase.Playing) return;

            game.Journal.Coins++;
            game.Journal.Log("Found a coin", LogColor.Green);
            game.Sound.Play(Sfx.Coin, transform.position);
            game.Effects.Burst(Fx.Star, transform.position, 5, 1.5f, 0.18f, 0.5f, 3f);
            gameObject.SetActive(false);
        }
    }
}
