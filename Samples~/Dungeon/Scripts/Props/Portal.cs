using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// The way out, on the platform. Lit and unlit are separate objects switched with SetActive,
    /// because a change of colour would not be recorded.
    /// </summary>
    public sealed class Portal : MonoBehaviour
    {
        [SerializeField] private GameObject dim;
        [SerializeField] private GameObject bright;
        [SerializeField] private Transform spinner;
        [SerializeField] private float spinSpeed = 45f;

        public bool IsLit => bright.activeSelf;

        public void SetLit(bool lit)
        {
            dim.SetActive(!lit);
            bright.SetActive(lit);
        }

        public void Tick(float dt)
        {
            if (IsLit) spinner.Rotate(0f, spinSpeed * dt, 0f, Space.Self);
        }
    }
}
