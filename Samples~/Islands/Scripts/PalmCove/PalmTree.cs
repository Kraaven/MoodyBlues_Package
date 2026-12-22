using System.Collections.Generic;
using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>A palm that drops a coconut when shaken or hit. The coconut is spawned from a prefab.</summary>
    public sealed class PalmTree : Interactable
    {
        private const int MostCoconuts = 8;

        private static readonly Queue<Carryable> Coconuts = new Queue<Carryable>();

        [SerializeField] private Transform crown;
        [SerializeField] private Transform drop;
        [SerializeField] private Carryable coconut;

        private float _shake, _readyAt;

        // With domain reload off, statics outlive Play mode.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetCoconuts() => Coconuts.Clear();

        public override string Prompt(IslanderPlayer player) => player.Held == null ? "Shake the palm" : null;

        public override void Use(IslanderPlayer player)
        {
            player.Face(transform.position - player.transform.position);
            player.Act("interact-right");
            Shake();
        }

        private void Shake()
        {
            _shake = 1f;
            var game = IslandsGame.Instance;
            game.Sound.Play(Sfx.Whoosh, transform.position, 0.8f, 0.7f);
            if (Time.time < _readyAt) return;
            _readyAt = Time.time + 2.5f;

            // Keep only a few around: the oldest one that nobody holds makes way.
            if (Coconuts.Count >= MostCoconuts)
            {
                Carryable oldest = Coconuts.Dequeue();
                if (oldest != null && oldest.Held) Coconuts.Enqueue(oldest);
                else if (oldest != null) Destroy(oldest.gameObject);
            }
            Carryable nut = Instantiate(coconut, drop.position, Random.rotation);
            nut.Launch(drop.position, Random.insideUnitSphere);
            Coconuts.Enqueue(nut);
            game.Journal.Did("Shook down a coconut");
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.relativeVelocity.magnitude > 3f && collision.rigidbody != null) Shake();
        }

        private void Update()
        {
            if (_shake <= 0f) return;
            _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * 1.4f);
            crown.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 26f) * 4f * _shake, 0f, Mathf.Sin(Time.time * 19f) * 3f * _shake);
        }
    }
}
