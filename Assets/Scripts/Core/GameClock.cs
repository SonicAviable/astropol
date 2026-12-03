using UnityEngine;

namespace NavalCommand.Core
{
    /// <summary>Игровое время с паузой и ускорением (как в варгеймах реального времени).</summary>
    public class GameClock : MonoBehaviour
    {
        public static readonly float[] Speeds = { 0f, 1f, 5f, 15f, 60f, 300f };

        [SerializeField] int speedIndex = 1;
        public double SimTimeSeconds { get; private set; }
        public float Scale => Speeds[speedIndex];

        public void SetSpeed(int index) => speedIndex = Mathf.Clamp(index, 0, Speeds.Length - 1);
        public void TogglePause() => SetSpeed(speedIndex == 0 ? 1 : 0);

        void Update() => SimTimeSeconds += Time.unscaledDeltaTime * Scale;
    }
}
