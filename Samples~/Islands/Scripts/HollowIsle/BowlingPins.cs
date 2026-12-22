using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>Old gravestones standing like bowling pins. The lever stands them up again.</summary>
    public sealed class BowlingPins : MonoBehaviour, ILeverTarget
    {
        [SerializeField] private Hittable[] pins;

        public string LeverPrompt => "Stand the stones up";

        private void OnEnable()
        {
            foreach (Hittable pin in pins) pin.Downed += OnDowned;
        }

        private void OnDisable()
        {
            foreach (Hittable pin in pins) pin.Downed -= OnDowned;
        }

        public void Pull()
        {
            foreach (Hittable pin in pins) pin.Restore();
        }

        private void OnDowned(Hittable downed)
        {
            var game = IslandsGame.Instance;
            int down = 0;
            foreach (Hittable pin in pins) down += pin.IsDown ? 1 : 0;
            game.Journal.Log("Knocked over a gravestone", LogColor.Gray);
            if (down < pins.Length) return;
            game.Journal.Did("Bowled a strike", LogColor.Green);
            game.Sound.Play(Sfx.Chime, downed.transform.position);
            game.Hud.Say("Strike!");
        }
    }
}
