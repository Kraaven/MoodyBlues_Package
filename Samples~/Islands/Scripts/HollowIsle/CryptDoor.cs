using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>
    /// The crypt stays shut until every lantern burns. Then the door swings and the roof slides back,
    /// so the inside can be seen, in the game and in the replay.
    /// </summary>
    public sealed class CryptDoor : MonoBehaviour
    {
        [SerializeField] private int lanterns = 8;
        [SerializeField] private Transform door;
        [SerializeField] private Collider doorway;
        [SerializeField] private Transform roof;
        [SerializeField] private Vector3 roofSlide = new Vector3(0f, 0.4f, -4f);
        [SerializeField] private Beacon beacon;

        private int _lit;
        private float _open;
        private Vector3 _roofClosed;

        private void Awake() => _roofClosed = roof.localPosition;

        public void LanternLit()
        {
            _lit++;
            var game = IslandsGame.Instance;
            game.Journal.Log("Lit a lantern", LogColor.Gray);
            if (_lit < lanterns)
            {
                game.Hud.Say("Lanterns " + _lit + "/" + lanterns);
                return;
            }
            game.Journal.Did("All lanterns lit", LogColor.Green);
            game.Sound.Play(Sfx.Creak, transform.position);
            game.Hud.Say("Something creaks open...");
            doorway.enabled = false;
            beacon.Light();
        }

        private void Update()
        {
            if (_lit < lanterns || _open >= 1f) return;
            _open = Mathf.MoveTowards(_open, 1f, Time.deltaTime * 0.45f);
            float eased = Mathf.SmoothStep(0f, 1f, _open);
            door.localRotation = Quaternion.Euler(0f, -110f * eased, 0f);
            roof.localPosition = _roofClosed + roofSlide * eased;
        }
    }
}
