using System;
using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>
    /// Something that reacts to being hit: it either topples over or breaks into planks. It puts
    /// itself back later, out of the player's sight.
    /// </summary>
    public sealed class Hittable : MonoBehaviour
    {
        private enum Reaction { Topple, Break }

        private const float MinimumSpeed = 2.5f;

        [SerializeField] private Reaction reaction;
        [SerializeField] private Rigidbody body;
        [SerializeField] private GameObject visual;
        [SerializeField] private Collider[] colliders;
        [SerializeField] private Fx debris = Fx.Plank;
        [SerializeField] private float restoreSeconds = 40f;

        private Vector3 _position;
        private Quaternion _rotation;
        private float _restoreAt;

        public bool IsDown { get; private set; }

        public event Action<Hittable> Downed;

        private void Awake()
        {
            _position = transform.localPosition;
            _rotation = transform.localRotation;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.relativeVelocity.magnitude < MinimumSpeed) return;
            var item = collision.collider.attachedRigidbody;
            if (item == null) return;
            Hit(item.linearVelocity);
        }

        public void Hit(Vector3 velocity)
        {
            var game = IslandsGame.Instance;
            Vector3 middle = transform.position + Vector3.up * 0.5f;
            _restoreAt = Time.time + restoreSeconds;

            if (reaction == Reaction.Break)
            {
                if (IsDown) return;
                IsDown = true;
                visual.SetActive(false);
                SetColliders(false);
                game.Effects.Burst(debris, middle, 9, 3.5f, 0.4f, 1.1f);
                game.Sound.Play(Sfx.Crack, middle);
            }
            else
            {
                body.isKinematic = false;
                body.linearVelocity = velocity * 0.5f + Vector3.up;
                body.angularVelocity = Vector3.Cross(Vector3.up, velocity).normalized * 3f;
                game.Sound.Play(Sfx.Thud, middle);
                if (IsDown) return;
                IsDown = true;
            }
            Downed?.Invoke(this);
        }

        public void Restore()
        {
            IsDown = false;
            if (body != null)
            {
                body.isKinematic = true;
                transform.localPosition = _position;
                transform.localRotation = _rotation;
            }
            if (reaction == Reaction.Break)
            {
                visual.SetActive(true);
                SetColliders(true);
            }
        }

        private void Update()
        {
            if (!IsDown) return;
            // Stop a toppled object once it has had time to fall, so it does not jitter for ever.
            if (body != null && !body.isKinematic && Time.time > _restoreAt - restoreSeconds + 5f) body.isKinematic = true;
            if (Time.time > _restoreAt && Vector3.Distance(IslandsGame.Instance.Player.transform.position, transform.position) > 10f)
                Restore();
        }

        private void SetColliders(bool on)
        {
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = on;
        }
    }
}
