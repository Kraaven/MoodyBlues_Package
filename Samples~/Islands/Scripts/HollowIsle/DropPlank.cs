using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>A loose plank in the bridge: it gives way a moment after being stepped on.</summary>
    public sealed class DropPlank : MonoBehaviour
    {
        [SerializeField] private Vector2 halfSize = new Vector2(1f, 0.7f);

        private Vector3 _rest;
        private float _stepped = -1f;

        private void Awake() => _rest = transform.localPosition;

        private void Update()
        {
            var player = IslandsGame.Instance.Player;
            if (_stepped < 0f)
            {
                Vector3 local = transform.InverseTransformPoint(player.transform.position);
                if (!player.Grounded || Mathf.Abs(local.x) > halfSize.x || Mathf.Abs(local.z) > halfSize.y || Mathf.Abs(local.y) > 0.8f) return;
                _stepped = Time.time;
                IslandsGame.Instance.Sound.Play(Sfx.Creak, transform.position, 1f, 1.5f);
                return;
            }

            float since = Time.time - _stepped;
            if (since < 0.45f) return;
            float fall = since - 0.45f;
            if (fall < 1f)
            {
                transform.localPosition = _rest + Vector3.down * (6f * fall * fall);
                transform.localRotation = Quaternion.Euler(fall * 50f, 0f, fall * 20f);
            }
            else if (since > 6f)
            {
                _stepped = -1f;
                transform.localPosition = _rest;
                transform.localRotation = Quaternion.identity;
            }
        }
    }
}
