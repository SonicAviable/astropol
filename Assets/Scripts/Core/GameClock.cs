using System;
using UnityEngine;

namespace NavalCommand.Core
{
    /// <summary>Игровое время: пауза и сжатие времени. Симуляция идёт фиксированными подшагами (см. SimWorld).</summary>
    public sealed class GameClock
    {
        public static readonly float[] Speeds = { 0f, 1f, 2f, 5f, 15f, 60f, 300f, 900f };
        public static readonly string[] Labels = { "II", "×1", "×2", "×5", "×15", "×60", "×300", "×900" };

        int index, lastRunning = 1;

        public GameClock(DateTime startUtc) { StartUtc = startUtc; }

        public DateTime StartUtc { get; }
        public double SimTime { get; private set; }
        public DateTime NowUtc => StartUtc.AddSeconds(SimTime);
        public int SpeedIndex => index;
        public bool Paused => index == 0;
        public float Scale => Speeds[index];

        public void SetSpeed(int i)
        {
            index = Mathf.Clamp(i, 0, Speeds.Length - 1);
            if (index > 0) lastRunning = index;
        }

        public void TogglePause() => SetSpeed(index == 0 ? lastRunning : 0);
        public void Faster() => SetSpeed(Mathf.Max(1, index + 1));
        public void Slower() => SetSpeed(Mathf.Max(1, index - 1));

        /// <summary>Секунды симуляции за кадр. Кадр ограничен 0.1 с, чтобы фризы не давали скачков.</summary>
        public double FrameDelta(float realDelta) => Math.Min(realDelta, 0.1f) * Scale;

        public void Tick(double dt) => SimTime += dt;
    }
}
