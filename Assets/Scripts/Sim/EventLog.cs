using System;
using System.Collections.Generic;

namespace NavalCommand.Sim
{
    public readonly struct LogEntry
    {
        public readonly double Time;
        public readonly Severity Severity;
        public readonly string Text;

        public LogEntry(double time, Severity severity, string text) { Time = time; Severity = severity; Text = text; }
    }

    /// <summary>Журнал событий игрока.</summary>
    public sealed class EventLog
    {
        public readonly List<LogEntry> Entries = new();
        public event Action<LogEntry> Added;

        public void Add(double time, Severity severity, string text)
        {
            var e = new LogEntry(time, severity, text);
            Entries.Add(e);
            Added?.Invoke(e);
        }
    }
}
