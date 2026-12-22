using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>Rises from its grave, drifts around it and dances when the player is close.</summary>
    public sealed class Ghost : MonoBehaviour
    {
        [SerializeField] private GameObject body;
        [SerializeField] private CharacterAnim anim;
        [SerializeField] private Sleeper sleeper;

        private Vector3 _grave;
        private bool _wanted;
        private float _height = -1f, _startAt, _phase;

        private void Awake()
        {
            _grave = transform.position;
            _phase = Random.value * 10f;
        }

        public void SetRisen(bool risen, float delay)
        {
            _wanted = risen;
            _startAt = Time.time + delay;
        }

        private void Update()
        {
            if (Time.time < _startAt || !sleeper.Near) return;
            if (!_wanted && _height <= -1f) return;

            var game = IslandsGame.Instance;
            if (!body.activeSelf)
            {
                body.SetActive(true);
                anim.Forget();
                game.Sound.Play(Sfx.Whoo, _grave, 0.7f, Random.Range(0.8f, 1.3f));
                game.Effects.Burst(Fx.Puff, _grave, 4, 1f, 0.3f, 0.8f, 1f);
            }

            _height = Mathf.MoveTowards(_height, _wanted ? 0.8f : -1f, Time.deltaTime);
            float time = Time.time * 0.6f + _phase;
            Vector3 player = game.Player.transform.position;
            bool near = Probe.Flat(player, transform.position) < 4f;
            float drift = _wanted ? Mathf.Clamp01(_height) : 0f;
            Vector3 position = _grave + new Vector3(Mathf.Cos(time), 0f, Mathf.Sin(time)) * (1.2f * drift);
            position.y += _height + Mathf.Sin(time * 3f) * 0.12f;
            transform.position = position;

            Vector3 look = near ? player - position : new Vector3(-Mathf.Sin(time), 0f, Mathf.Cos(time));
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 4f);
            anim.Play(near ? "emote-yes" : "idle");
            // The dance clip does not loop, so ask for it again after each nod.
            if (near && Mathf.Repeat(time, 0.7f) < Time.deltaTime) anim.Forget();

            if (!_wanted && _height <= -1f) body.SetActive(false);
        }
    }
}
