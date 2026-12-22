using System.Collections;
using System.Collections.Generic;
using MoodyBlues;
using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// Custom recording control, the part of the sample to copy into your own game. The game never
    /// depends on it: with no recorder, no key or no network everything plays the same.
    /// </summary>
    public sealed class SampleRecording
    {
        /// <summary>The recording's name and only tag on MoodyBlues.</summary>
        public const string Label = "Dungeon";
        private const string Tag = "Sample";

        private const float StartPatience = 3f;

        private int _generation;
        private bool _started;
        private bool _answered;

        /// <summary>True once the service has accepted the recording, and while it runs.</summary>
        public bool IsLive =>
            _started && MoodyBluesSessionManager.Instance != null && MoodyBluesSessionManager.Instance.IsRecording;

        /// <summary>
        /// Starts recording and waits a moment for the answer. A recording that connects later still
        /// begins with the scene as it is by then, so the game need not wait longer.
        /// </summary>
        public IEnumerator Start()
        {
            _started = false;
            _answered = false;
            int generation = ++_generation;

            MoodyBluesSessionManager recorder = MoodyBluesSessionManager.Instance;
            if (recorder == null) yield break;

            // Label and tags are read when recording starts, so they have to be set first.
            recorder.ClearTags();
            recorder.AddTag(Tag);
            recorder.SetLabel(Label);
            recorder.StartRecording(started =>
            {
                // An answer for an earlier run must not light up this one.
                if (generation != _generation) return;
                _answered = true;
                _started = started;
            });

            float deadline = Time.unscaledTime + StartPatience;
            while (!_answered && Time.unscaledTime < deadline) yield return null;
        }

        /// <summary>Ends the recording. True if there was one to end.</summary>
        public bool Stop()
        {
            bool wasLive = IsLive;
            _generation++;
            _started = false;

            MoodyBluesSessionManager recorder = MoodyBluesSessionManager.Instance;
            if (recorder != null && recorder.IsRecording) recorder.StopRecording();
            return wasLive;
        }
    }
}
