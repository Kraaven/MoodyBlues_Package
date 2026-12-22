using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>What footsteps sound like on this collider. Anything without it sounds like wood.</summary>
    public sealed class Surface : MonoBehaviour
    {
        [SerializeField] private Sfx step = Sfx.StepSand;

        public Sfx Step => step;
    }
}
