using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    public enum Sound { Thud, Coin, Whoosh, Hit, Clatter, Hurt, Door, Chime, Victory, Defeat }

    /// <summary>
    /// All sound is synthesised at startup, so the sample ships no audio files. Sound is heard while
    /// playing but is not part of a recording.
    /// </summary>
    public sealed class SynthAudio : MonoBehaviour
    {
        private const int Rate = 22050;

        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.5f;
        [SerializeField] private int voices = 8;

        private AudioClip[] _clips;
        private AudioSource[] _sources;
        private AudioSource _rumble;
        private AudioSource _hum;
        private int _nextSource;

        private delegate float Wave(float time, float progress);

        private void Awake()
        {
            var noise = new SeededRandom(1234);
            float Noise() => noise.Value() * 2f - 1f;
            float low = 0f;
            // One-pole low-pass, which turns hiss into wind and weight.
            float Muffled(float amount) => low += (Noise() - low) * amount;

            _clips = new AudioClip[System.Enum.GetValues(typeof(Sound)).Length];
            Make(Sound.Thud, 0.35f, (t, p) => (Sine(70f - 30f * p, t) + Muffled(0.04f)) * Decay(p, 6f) * 0.9f);
            Make(Sound.Coin, 0.22f, (t, p) => Sine(p < 0.3f ? 988f : 1319f, t) * Decay(p, 4f) * 0.35f);
            Make(Sound.Whoosh, 0.22f, (t, p) => Muffled(0.05f + 0.3f * p) * Mathf.Sin(p * Mathf.PI) * 0.6f);
            Make(Sound.Hit, 0.18f, (t, p) => (Noise() * 0.5f + Sine(150f - 90f * p, t)) * Decay(p, 7f) * 0.7f);
            Make(Sound.Clatter, 0.5f, (t, p) => Noise() * Mathf.Pow(Mathf.Abs(Mathf.Sin(p * p * 38f)), 8f) * Decay(p, 2f) * 0.6f);
            Make(Sound.Hurt, 0.3f, (t, p) => Square(220f - 120f * p, t) * Decay(p, 4f) * 0.3f);
            Make(Sound.Door, 0.6f, (t, p) => Square(90f + 40f * p + 8f * Sine(31f, t), t) * Mathf.Sin(p * Mathf.PI) * 0.12f);
            Make(Sound.Chime, 1.2f, (t, p) => (Sine(523f, t) + Sine(784f, t) * 0.7f + Sine(1047f, t) * 0.5f) * Decay(p, 3f) * 0.22f);
            Make(Sound.Victory, 1.8f, (t, p) => Arpeggio(t, p, 392f, 494f, 587f, 784f));
            Make(Sound.Defeat, 1.8f, (t, p) => Arpeggio(t, p, 330f, 262f, 220f, 165f));

            _sources = new AudioSource[voices];
            for (int i = 0; i < voices; i++) _sources[i] = NewSource(false);

            _rumble = NewSource(true);
            // Loops are built from whole cycles so that they join without a click.
            _rumble.clip = Clip("Rumble", 2f, (t, p) => (Muffled(0.02f) * 2.5f + Sine(41f, t) * 0.4f) * Mathf.Min(1f, 20f * Mathf.Min(p, 1f - p)));
            _hum = NewSource(true);
            _hum.clip = Clip("Hum", 2f, (t, p) => (Sine(110f, t) + Sine(165f, t) * 0.5f + Sine(221f, t) * 0.3f) * (0.75f + 0.25f * Sine(3f, t)) * 0.2f);
        }

        public void Play(Sound sound, float pitch = 1f, float volume = 1f)
        {
            AudioSource source = _sources[_nextSource];
            _nextSource = (_nextSource + 1) % _sources.Length;
            source.pitch = pitch;
            source.volume = volume * masterVolume;
            source.clip = _clips[(int)sound];
            source.Play();
        }

        public void SetRumble(float volume) => SetLoop(_rumble, volume);

        public void SetHum(float volume) => SetLoop(_hum, volume);

        public void StopAll()
        {
            foreach (AudioSource source in _sources) source.Stop();
            SetRumble(0f);
            SetHum(0f);
        }

        private void SetLoop(AudioSource loop, float volume)
        {
            loop.volume = volume * masterVolume;
            if (volume > 0.001f && !loop.isPlaying) loop.Play();
            else if (volume <= 0.001f && loop.isPlaying) loop.Stop();
        }

        private AudioSource NewSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            return source;
        }

        private void Make(Sound sound, float seconds, Wave wave) => _clips[(int)sound] = Clip(sound.ToString(), seconds, wave);

        private static AudioClip Clip(string name, float seconds, Wave wave)
        {
            var samples = new float[Mathf.CeilToInt(seconds * Rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)Rate;
                // A few milliseconds of fade-in stops the first sample from clicking.
                float attack = Mathf.Min(1f, i / (Rate * 0.004f));
                samples[i] = Mathf.Clamp(wave(time, i / (float)samples.Length) * attack, -1f, 1f);
            }

            var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float Sine(float frequency, float time) => Mathf.Sin(2f * Mathf.PI * frequency * time);

        private static float Square(float frequency, float time) => Sine(frequency, time) >= 0f ? 1f : -1f;

        private static float Decay(float progress, float rate) => Mathf.Exp(-rate * progress) * (1f - progress);

        private static float Arpeggio(float time, float progress, params float[] notes)
        {
            int note = Mathf.Min(notes.Length - 1, (int)(progress * 6f));
            float since = progress - note / 6f;
            return (Sine(notes[note], time) + Sine(notes[note] * 2f, time) * 0.3f) * Mathf.Exp(-3f * since) * (1f - progress) * 0.35f;
        }
    }
}
