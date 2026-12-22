using System.Collections.Generic;
using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>
    /// Plays clips by name on the sample's controllers, which have one state per clip and no transitions.
    /// Works for the player, the animals and the graveyard characters.
    /// </summary>
    public sealed class CharacterAnim : MonoBehaviour
    {
        private const float BlendSeconds = 0.1f;
        private static readonly Dictionary<string, int> Hashes = new Dictionary<string, int>();

        [SerializeField] private Animator animator;

        private string _current;

        public void Play(string clip, float blend = BlendSeconds)
        {
            if (animator == null) return;
            if (!animator.isActiveAndEnabled)
            {
                _current = null; // It will be asked for again once the animator is back on.
                return;
            }
            if (clip == _current) return;
            if (!Hashes.TryGetValue(clip, out int hash))
            {
                hash = Animator.StringToHash(clip);
                Hashes.Add(clip, hash);
            }
            if (!animator.HasState(0, hash)) return;
            _current = clip;
            animator.CrossFadeInFixedTime(hash, blend);
        }

        /// <summary>Blends straight into the last pose of a clip, without playing what leads up to it.</summary>
        public void HoldEnd(string clip, float blend)
        {
            _current = clip;
            // Past the end of a clip that does not loop is its last frame.
            animator.CrossFadeInFixedTime(clip, blend, 0, 10f);
        }

        // A disabled animator forgets its state, so the next Play must not be skipped.
        private void OnDisable() => _current = null;

        public void Forget() => _current = null;
    }
}
