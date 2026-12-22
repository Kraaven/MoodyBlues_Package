using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>Gentle endless motion for floating things and foam, only while the player is near.</summary>
    public sealed class Ambient : MonoBehaviour
    {
        [SerializeField] private float height = 0.06f;
        [SerializeField] private float tilt = 3f;
        [SerializeField] private float grow;
        [SerializeField] private float period = 3f;
        [SerializeField] private float range = 40f;

        private Vector3 _position, _scale;
        private Quaternion _rotation;

        private void Awake()
        {
            _position = transform.localPosition;
            _rotation = transform.localRotation;
            _scale = transform.localScale;
        }

        private void Update()
        {
            if (Vector3.Distance(IslandsGame.Instance.Player.transform.position, transform.position) > range) return;
            float wave = Mathf.Sin((Time.time / period + _position.x * 0.13f) * Mathf.PI * 2f);
            if (height != 0f) transform.localPosition = _position + Vector3.up * (wave * height);
            if (tilt != 0f) transform.localRotation = _rotation * Quaternion.Euler(wave * tilt, 0f, wave * tilt * 0.6f);
            if (grow != 0f) transform.localScale = _scale * (1f + (wave * 0.5f + 0.5f) * grow);
        }
    }
}
