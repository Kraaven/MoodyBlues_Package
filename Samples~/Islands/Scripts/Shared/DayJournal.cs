using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>What happened today: the lines of the day card, and the markers written into the replay.</summary>
    public sealed class DayJournal
    {
        private const float RepeatSeconds = 1f;

        private readonly List<string> _deeds = new List<string>();
        private readonly Dictionary<string, float> _lastLogged = new Dictionary<string, float>();

        /// <summary>Coins found today.</summary>
        public int Coins { get; set; }

        public float StartedAt { get; private set; }

        public void NewDay()
        {
            _deeds.Clear();
            StartedAt = Time.time;
        }

        /// <summary>Writes a marker into the recording, at most once a second for the same text.</summary>
        public void Log(string message, LogColor color)
        {
            if (_lastLogged.TryGetValue(message, out float last) && Time.time - last < RepeatSeconds) return;
            _lastLogged[message] = Time.time;
            MoodyBluesLog.Info(message, color);
        }

        /// <summary>Logs something and lists it on today's card.</summary>
        public void Did(string deed, LogColor color = LogColor.Gray)
        {
            Log(deed, color);
            if (!_deeds.Contains(deed)) _deeds.Add(deed);
        }

        /// <summary>The day in a few lines.</summary>
        public string Card()
        {
            var card = new StringBuilder();
            if (_deeds.Count == 0) card.Append("A quiet day.\n");
            // The card has room for a dozen lines; the latest are the freshest memories.
            for (int i = Mathf.Max(0, _deeds.Count - 12); i < _deeds.Count; i++) card.Append(_deeds[i]).Append('\n');
            if (Coins == 1) card.Append("Picked up a coin\n");
            else if (Coins > 1) card.Append("Picked up ").Append(Coins).Append(" coins\n");
            return card.ToString();
        }
    }
}
