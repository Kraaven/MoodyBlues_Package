using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>The skeleton at the altar, who waves at visitors.</summary>
    public sealed class Greeter : MonoBehaviour
    {
        [SerializeField] private CharacterAnim anim;
        [SerializeField] private Sleeper sleeper;

        private float _next;
        private bool _waving, _met;

        private void Update()
        {
            if (!sleeper.Near || Time.time < _next) return;
            var game = IslandsGame.Instance;
            bool near = Vector3.Distance(game.Player.transform.position, transform.position) < 4f;
            _waving = near && !_waving;
            _next = Time.time + (_waving ? 0.9f : 0.6f);
            anim.Forget();
            anim.Play(_waving ? "interact-right" : "sit");
            if (!near || _met) return;
            _met = true;
            game.Journal.Did("Met the keeper of the crypt", LogColor.Green);
        }
    }
}
