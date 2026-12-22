using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>The flag on top of the watch tower, hoisted and lowered along its pole.</summary>
    public sealed class FlagPole : Interactable
    {
        [SerializeField] private Transform flag;
        [SerializeField] private float travel = 2.2f;

        private Vector3 _low;
        private bool _raised;
        private float _height;

        private void Awake() => _low = flag.localPosition;

        public override string Prompt(IslanderPlayer player) => _raised ? "Lower the flag" : "Raise the flag";

        public override void Use(IslanderPlayer player)
        {
            _raised = !_raised;
            player.Act("interact-right");
            IslandsGame.Instance.Sound.Play(Sfx.Flap, transform.position);
            if (_raised) IslandsGame.Instance.Journal.Did("Raised the flag");
        }

        private void Update()
        {
            float wanted = _raised ? travel : 0f;
            if (Mathf.Approximately(_height, wanted)) return;
            _height = Mathf.MoveTowards(_height, wanted, Time.deltaTime * 1.3f);
            flag.localPosition = _low + Vector3.up * _height;
        }
    }
}
