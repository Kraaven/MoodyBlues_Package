using System;
using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    public enum Sfx
    {
        StepSand, StepWood, StepSnow, StepGrass, Boom, Splash, Coin, Bell, Clack, Flap, Whoo, Pop,
        Thud, Crack, Lullaby, Pet, Chime, Creak, Whoosh
    }

    /// <summary>
    /// Every sound in the sample, made from sine waves and noise when the scene starts, so no audio
    /// files are shipped. Sound is not part of a recording.
    /// </summary>
    public sealed class SynthAudio : MonoBehaviour
    {
        private const int Rate = 22050;
        private const float HearingRange = 45f;

        [SerializeField] private AudioSource[] voices;
        [SerializeField] private AudioSource waves;
        [SerializeField] private Transform listener;
        [SerializeField] private float masterVolume = 0.5f;

        private AudioClip[] _clips;
        private int _next;
        private System.Random _random;

        private void Awake()
        {
            _random = new System.Random(7);
            _clips = new AudioClip[Enum.GetValues(typeof(Sfx)).Length];
            Add(Sfx.StepSand, 0.09f, Noise(0.12f, 30f));
            Add(Sfx.StepSnow, 0.13f, Noise(0.45f, 22f));
            Add(Sfx.StepGrass, 0.09f, Noise(0.25f, 35f));
            Add(Sfx.StepWood, 0.1f, t => Sine(t, 150f) * Fade(t, 45f));
            Add(Sfx.Boom, 0.8f, Mix(Noise(0.06f, 5f), t => Sine(t, 70f - 40f * t) * Fade(t, 6f)));
            Add(Sfx.Splash, 0.6f, t => Noise(0.5f, 6f)(t) * Mathf.Min(1f, t * 25f));
            Add(Sfx.Coin, 0.35f, t => Sine(t, t < 0.08f ? 988f : 1319f) * Fade(t, 9f) * 0.5f);
            Add(Sfx.Bell, 1.6f, t => (Sine(t, 660f) + 0.5f * Sine(t, 1610f) + 0.3f * Sine(t, 2480f)) * Fade(t, 3f) * 0.4f);
            Add(Sfx.Clack, 0.08f, t => (Sine(t, 420f) + Sine(t, 610f)) * Fade(t, 80f) * 0.4f);
            Add(Sfx.Flap, 0.5f, t => Noise(0.08f, 5f)(t) * (0.6f + 0.4f * Sine(t, 11f)));
            Add(Sfx.Whoo, 1.4f, t => Sine(t, 330f + 60f * Sine(t, 1.3f)) * Mathf.Sin(Mathf.PI * t / 1.4f) * 0.35f);
            Add(Sfx.Pop, 0.45f, Mix(Noise(0.7f, 14f), t => Sine(t, 500f - 600f * t) * Fade(t, 12f)));
            Add(Sfx.Thud, 0.25f, t => Sine(t, 95f - 120f * t) * Fade(t, 18f));
            Add(Sfx.Crack, 0.3f, Noise(0.35f, 16f));
            Add(Sfx.Lullaby, 3.2f, Melody(new[] { 659f, 587f, 523f, 440f, 523f, 392f }, 0.5f, 2.2f));
            Add(Sfx.Pet, 0.4f, Melody(new[] { 784f, 1047f }, 0.12f, 8f));
            Add(Sfx.Chime, 1.2f, Melody(new[] { 523f, 659f, 784f, 1047f }, 0.14f, 4f));
            Add(Sfx.Creak, 0.7f, t => Sine(t, 180f + 90f * Sine(t, 3f)) * Sine(t, 37f) * Mathf.Sin(Mathf.PI * t / 0.7f) * 0.4f);
            Add(Sfx.Whoosh, 0.35f, t => Noise(0.15f, 0f)(t) * Mathf.Sin(Mathf.PI * t / 0.35f));

            // The sea: soft noise that swells every four seconds. 8 s is two swells, so the loop is seamless.
            Func<float, float> wash = Noise(0.035f, 0f);
            waves.clip = Clip("Waves", 8f, t => wash(t) * (0.55f + 0.45f * Sine(t, 0.25f)));
            waves.loop = true;
            waves.volume = masterVolume * 0.35f;
            waves.Play();
        }

        /// <summary>Plays a sound, quieter the further it is from the camera.</summary>
        public void Play(Sfx sound, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            float near = 1f - Mathf.Clamp01(Vector3.Distance(position, listener.position) / HearingRange);
            if (near <= 0f) return;
            AudioSource voice = voices[_next];
            _next = (_next + 1) % voices.Length;
            voice.pitch = pitch;
            voice.PlayOneShot(_clips[(int)sound], volume * near * masterVolume);
        }

        private void Add(Sfx sound, float seconds, Func<float, float> sample) =>
            _clips[(int)sound] = Clip(sound.ToString(), seconds, sample);

        private static AudioClip Clip(string name, float seconds, Func<float, float> sample)
        {
            var data = new float[(int)(seconds * Rate)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                // A few milliseconds of fade at both ends prevent clicks.
                float edge = Mathf.Clamp01(Mathf.Min(t, seconds - t) * 200f);
                data[i] = Mathf.Clamp(sample(t), -1f, 1f) * edge;
            }
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Sine(float t, float hertz) => Mathf.Sin(2f * Mathf.PI * hertz * t);

        private static float Fade(float t, float speed) => Mathf.Exp(-speed * t);

        /// <summary>White noise through a one-pole filter: a low softness is a rumble, 1 is a hiss.</summary>
        private Func<float, float> Noise(float softness, float decay)
        {
            float last = 0f;
            float gain = 0.6f / Mathf.Sqrt(softness);
            return t =>
            {
                last += softness * ((float)(_random.NextDouble() * 2.0 - 1.0) - last);
                return last * gain * Fade(t, decay);
            };
        }

        private static Func<float, float> Mix(Func<float, float> a, Func<float, float> b) => t => (a(t) + b(t)) * 0.6f;

        private static Func<float, float> Melody(float[] notes, float spacing, float decay) => t =>
        {
            float sum = 0f;
            for (int i = 0; i < notes.Length; i++)
            {
                float since = t - i * spacing;
                if (since > 0f) sum += Sine(since, notes[i]) * Fade(since, decay) * Mathf.Min(1f, since * 60f);
            }
            return sum * 0.3f;
        };
    }
}
