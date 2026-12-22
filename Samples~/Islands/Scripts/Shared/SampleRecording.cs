using System;
using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>
    /// Custom recording control: label and tags are set, then recording starts; it stops when the game
    /// says so or the app is paused. The game never depends on it: with no recorder, no key or no
    /// network everything plays the same.
    /// </summary>
    public sealed class SampleRecording : MonoBehaviour
    {
        /// <summary>The recording's name and only tag on MoodyBlues.</summary>
        public const string Label = "Islands";
        private const string Tag = "Sample";

        /// <summary>A start can take 60 s to fail; the game only waits this long before carrying on.</summary>
        private const float WaitSeconds = 3f;

        private Action _then;
        private float _deadline;
        private int _attempt;

        /// <summary>True once the recording has really started and until it is stopped.</summary>
        public bool Recording { get; private set; }

        /// <summary>Starts a recording and calls <paramref name="then"/> once, started or not.</summary>
        public void Begin(Action then)
        {
            _then = then;
            _deadline = Time.unscaledTime + WaitSeconds;
            int attempt = ++_attempt;

            var recorder = MoodyBluesSessionManager.Instance;
            if (recorder == null)
            {
                Continue();
                return;
            }

            // Both are read when the recording starts, so they must be set first.
            recorder.ClearTags();
            recorder.SetLabel(Label);
            recorder.AddTag(Tag);
            recorder.StartRecording(started =>
            {
                if (attempt != _attempt || this == null) return;
                Recording = started;
                Continue();
            });
        }

        /// <summary>
        /// Stops recording. <paramref name="onDone"/> hears how it went once the service has confirmed
        /// that it has everything, which can take a moment.
        /// </summary>
        public void End(Action<StopResult> onDone = null)
        {
            _attempt++;
            Recording = false;
            _then = null;
            var recorder = MoodyBluesSessionManager.Instance;
            if (recorder != null) recorder.StopRecording(onDone);
            else onDone?.Invoke(StopResult.NotRecording);
        }

        private void Update()
        {
            if (_then != null && Time.unscaledTime >= _deadline) Continue();
        }

        private void Continue()
        {
            Action then = _then;
            _then = null;
            then?.Invoke();
        }

        // Phones and headsets may close a paused app without any further call.
        private void OnApplicationPause(bool paused)
        {
            if (paused) End();
        }
    }
}
