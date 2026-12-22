using System.Collections;
using MoodyBlues;
using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>The recorded log of the layout, the two endings and getting back to the title.</summary>
    public sealed partial class DungeonGame
    {
        private void LogLayout()
        {
            // Retries happened before recording started, so they are reported now.
            for (int i = 0; i < Layout.FailedAttempts.Count; i++)
            {
                string why = Layout.FailedAttempts[i] == AttemptFailure.DeadEnd ? "Dead end" : "Too small";
                MoodyBluesLog.Warning($"{why}, retrying (attempt {i + 2})");
            }
            MoodyBluesLog.Info($"Seed {Layout.SeedName}: {Layout.ReachableCount} cells, diamond {Layout.MaxDistance} steps away");
        }

        private void EndRun(bool won, string cause)
        {
            // Two things can end a run in the same frame; the first one counts.
            if (!InPlay) return;
            Enter(DungeonPhase.Ending);

            cameraRig.EndOverview();
            torchLights.SetOverview(false);
            synth.SetRumble(0f);
            synth.SetHum(0f);
            synth.Play(won ? Sound.Victory : Sound.Defeat);
            hud.SetPrompt(won ? "Escaped!" : cause);

            if (won)
            {
                player.Celebrate();
                effects.Stars(player.transform.position + Vector3.up * 2f, 16, 0.6f);
                MoodyBluesLog.Info($"Escaped in {RunStats.Clock(_stats.Seconds)} with {_stats.Coins} coins", LogColor.Violet);
            }
            else
            {
                MoodyBluesLog.Error(cause);
            }

            StartCoroutine(Finish(won, cause));
        }

        private IEnumerator Finish(bool won, string cause)
        {
            // The final pose belongs in the recording.
            yield return new WaitForSeconds(EndPoseSeconds);

            bool recorded = _recording.Stop();
            if (won) _bestSeconds = Mathf.Min(_bestSeconds, _stats.Seconds);

            string best = _bestSeconds < float.MaxValue ? RunStats.Clock(_bestSeconds) : "none yet";
            // One line per row of labels on the card.
            string values = $"{Layout.SeedName}\n{RunStats.Clock(_stats.Seconds)}\n{_stats.Coins}\n{_stats.SkeletonsBeaten}\n{best}";
            string recording = recorded
                ? $"Recorded as \"{SampleRecording.Label}\". Open your project on MoodyBlues to watch it."
                : "Not recording";
            hud.ShowEnd(won ? "You escaped" : cause, values, recording);
            Enter(DungeonPhase.Result);
        }

        private void TickResult(float dt)
        {
            player.Tick(dt, Vector2.zero, false, false);
            TickWorld(dt);

            // Keys still held from the fight must not skip the card.
            if (_phaseTime < 0.6f) return;
            if (_input.Again) Restart(Layout.SeedName);
            else if (_input.Interact) Restart(null);
        }

        private void Restart(string seed)
        {
            _replaySeed = seed;
            TearDown();
            spawner.Sink();
            synth.Play(Sound.Thud, 0.5f);
            Enter(DungeonPhase.Sinking);
        }

        // Stops everything that acts on the dungeon and puts the player back. The pieces remain.
        private void TearDown()
        {
            StopAllCoroutines();
            _recording.Stop();
            _props.Clear();
            skeletons.Clear();
            collapse.Clear();
            trail.Clear();
            torchLights.Clear();
            effects.Clear();
            minimap.Hide();
            synth.StopAll();
            portal.SetLit(false);
            hud.HideEnd();

            // The relic may be on the player's back.
            if (_relic != null) _relic.gameObject.SetActive(false);
            _relic = null;

            player.gameObject.SetActive(true);
            player.MovementLimit = PlatformLimit;
            player.Revive(playerStart.position);
            cameraRig.EndOverview();
            cameraRig.Snap();
        }

        private void FinishSinking()
        {
            string seed = _replaySeed;
            _replaySeed = null;
            ShowTitle(seed ?? SeedText.Random(System.Environment.TickCount));
            if (seed != null) Begin(seed);
        }

        private void ShowTitle(string seed)
        {
            player.MovementLimit = PlatformLimit;
            portal.SetLit(false);
            minimap.Hide();
            cameraRig.SetTitle(true);
            hud.ShowTitle(seed);
            hud.SetNotice(_runs >= RunsBeforeNotice ? "Restart Play mode to give the recorder a fresh start" : string.Empty);
            Enter(DungeonPhase.Title);
        }
    }
}
