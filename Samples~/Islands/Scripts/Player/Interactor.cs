using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>Picks the usable thing the player means, by distance and facing, and runs the E, Q and click keys.</summary>
    public sealed class Interactor : MonoBehaviour
    {
        private const float MaxHeightDifference = 2.5f;

        /// <summary>The prompt to show this frame, or null.</summary>
        public string Prompt { get; private set; }

        public void Clear() => Prompt = null;

        public void Tick(IslanderPlayer player)
        {
            Interactable target = FindTarget(player, out string prompt);
            Carryable held = player.Held;

            Prompt = target != null ? "E  " + prompt
                : held != null ? "Click  Throw    Q  Put down"
                : null;

            if (IslandsInput.InteractPressed && target != null) target.Use(player);
            else if (IslandsInput.PutDownPressed && held != null) player.PutDown();
            else if (IslandsInput.UsePressed && held != null) player.Throw();
        }

        private static Interactable FindTarget(IslanderPlayer player, out string prompt)
        {
            Vector3 position = player.transform.position;
            Vector3 facing = player.Facing;
            Interactable best = null;
            float bestScore = float.MaxValue;
            prompt = null;

            // Backwards, so that nothing is skipped if a prompt check removes an entry.
            for (int i = Interactable.All.Count - 1; i >= 0; i--)
            {
                Interactable item = Interactable.All[i];
                Vector3 to = item.Point - position;
                if (Mathf.Abs(to.y) > MaxHeightDifference) continue;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance > item.Range) continue;

                // Something behind the player counts as further away.
                float score = distance / item.Range + (distance > 0.3f ? (1f - Vector3.Dot(facing, to / distance)) * 0.5f : 0f);
                score -= item.Priority * 2f;
                if (score >= bestScore) continue;

                string text = item.Prompt(player);
                if (text == null) continue;
                best = item;
                bestScore = score;
                prompt = text;
            }
            return best;
        }
    }
}
