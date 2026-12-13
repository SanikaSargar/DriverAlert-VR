using UnityEngine;

namespace DriverAlert
{
    /// <summary>
    /// Desktop-only on-screen readout for testing Stage 1 (OnGUI is NOT visible inside the headset).
    /// Also logs every level change to the Console.
    /// </summary>
    public class RiskDebugReadout : MonoBehaviour
    {
        public RiskEngine engine;
        public Telemetry player;
        public bool showOnScreen = true;

        GUIStyle _style;

        void OnEnable() { if (engine != null) engine.OnRiskChanged += OnChanged; }
        void OnDisable() { if (engine != null) engine.OnRiskChanged -= OnChanged; }

        void OnChanged(RiskLevel level)
        {
            Debug.Log($"[RiskEngine] {level}  TTC={Fmt(engine.TimeToClosest)}s  sep={Fmt(engine.Separation)}m  dist={Fmt(engine.CurrentDistance)}m");
        }

        static string Fmt(float v) { return float.IsInfinity(v) ? "inf" : v.ToString("F1"); }

        void OnGUI()
        {
            if (!showOnScreen || engine == null) return;

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            }

            _style.normal.textColor = engine.Level == RiskLevel.Red ? Color.red
                                    : engine.Level == RiskLevel.Yellow ? Color.yellow
                                    : Color.green;

            string speed = player != null ? $"Speed: {player.SpeedKmh:F0} km/h\n" : "";
            GUI.Label(new Rect(20, 20, 600, 200),
                $"{speed}Risk: {(engine.DataValid ? engine.Level.ToString() : "DATA UNAVAILABLE")}\nMeeting: {Fmt(engine.TimeToClosest)} s | TTC: {Fmt(engine.TimeToCollision)} s\n" +
                $"Predicted sep: {Fmt(engine.Separation)} m\nDistance: {Fmt(engine.CurrentDistance)} m\n" +
                $"Score: {engine.Score:F2}   System: {(engine.systemActive ? "ON" : "OFF")}", _style);
        }
    }
}
