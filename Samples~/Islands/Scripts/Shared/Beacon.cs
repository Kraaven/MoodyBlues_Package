using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>The tall light each island shows once its big activity is done, visible from the sea.</summary>
    public sealed class Beacon : MonoBehaviour
    {
        [SerializeField] private GameObject unlit;
        [SerializeField] private GameObject lit;

        public bool IsLit { get; private set; }

        public void Light()
        {
            if (IsLit) return;
            IsLit = true;
            unlit.SetActive(false);
            lit.SetActive(true);
            var game = IslandsGame.Instance;
            game.Effects.Burst(Fx.Star, lit.transform.position + Vector3.up, 14, 4f, 0.5f, 1.4f, 4f);
            game.Sound.Play(Sfx.Chime, game.Player.transform.position);
            game.BeaconLit();
        }
    }
}
