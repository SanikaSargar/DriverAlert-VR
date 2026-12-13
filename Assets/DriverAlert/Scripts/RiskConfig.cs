using UnityEngine;

namespace DriverAlert
{
    /// <summary>
    /// All tunable numbers in one asset.
    /// Create via: Right-click in Project > Create > DriverAlert > Risk Config
    /// </summary>
    [CreateAssetMenu(fileName = "RiskConfig", menuName = "DriverAlert/Risk Config")]
    public class RiskConfig : ScriptableObject
    {
        [Header("Prediction")]
        [Tooltip("How far ahead (seconds) the linear projection looks.")]
        public float horizonSeconds = 30f;

        [Header("Red thresholds (imminent)")]
        public float redTimeToClosest = 6f;
        public float redSeparation = 10f;

        [Header("Yellow thresholds (caution)")]
        public float yellowTimeToClosest = 15f;
        public float yellowSeparation = 25f;

        [Header("Proximity safety net (only while closing)")]
        [Tooltip("Straight-line projection is weak on hairpins, so this forces a minimum level when vehicles are simply very close and approaching.")]
        public float proximityYellowMeters = 40f;
        public float proximityRedMeters = 15f;

        [Header("Road footprint prediction")]
        [Min(0)] public float footprintMargin = 0.15f;
        [Min(0)] public float lateralDeadband = 0.2f;

        [Header("Stability")]
        [Tooltip("Level must stay lower for this long before it de-escalates. Escalation is instant.")]
        public float deEscalateHoldSeconds = 0.5f;

        [Header("Lane warnings")]
        public float roadHalfWidth = 4f;
        public float laneConflictSeconds = 15f;
        [Header("Speed warnings (km/h)")]
        public float speedLimitKmh = 40f;
        public float orangeOverspeedKmh = 10f;
        public float redOverspeedKmh = 20f;
        [Header("Crash / SOS")]
        [Tooltip("Deceleration (in g) that counts as a crash. Synopsis uses 3 g.")]
        public float crashThresholdG = 3f;
        [Tooltip("Ignore sudden stops when travelling slower than this (avoids false triggers).")]
        public float crashMinSpeedKmh = 15f;
        [Tooltip("10 s is good for demos. Synopsis uses 30 s.")]
        public float sosCountdownSeconds = 10f;
    }
}
