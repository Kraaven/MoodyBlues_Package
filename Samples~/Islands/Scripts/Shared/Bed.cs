using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>
    /// A bedroll, a bed or a coffin. Its cover (blanket or lid) moves between an open and a closed pose.
    /// </summary>
    public sealed class Bed : Interactable
    {
        [SerializeField] private Transform lie;
        [SerializeField] private Transform stand;
        [SerializeField] private Transform head;
        [SerializeField] private Transform cover;
        [SerializeField] private Vector3 coverClosedOffset;

        private Vector3 _open;
        private Vector3 _target;
        private bool _ready;

        public Vector3 LiePosition => lie.position;
        public Quaternion LieRotation => lie.rotation;
        public Vector3 StandPosition => stand.position;
        public Vector3 HeadPosition => head.position;

        public override string Prompt(IslanderPlayer player) => "Go to sleep";

        public override void Use(IslanderPlayer player) => IslandsGame.Instance.Sleep(this);

        private void Awake() => Remember();

        // The game may cover a bed before this Awake has run.
        private void Remember()
        {
            if (_ready) return;
            _ready = true;
            _open = _target = cover.localPosition;
        }

        public void Cover(bool closed, bool atOnce)
        {
            Remember();
            _target = closed ? _open + coverClosedOffset : _open;
            if (atOnce) cover.localPosition = _target;
        }

        private void Update() => cover.localPosition = Vector3.MoveTowards(cover.localPosition, _target, 1.5f * Time.deltaTime);
    }
}
