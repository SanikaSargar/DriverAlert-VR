using System;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DriverAlert
{
    /// <summary>
    /// Crash detection + user-cancellable SOS countdown + MOCK dispatch screen.
    /// Never contacts a real emergency service.
    /// Attach to the SAME GameObject as the player car's Rigidbody (so OnCollisionEnter fires here).
    /// </summary>
    public class CrashSOS : MonoBehaviour
    {
        public enum State { Monitoring, Countdown, Dispatched, Cancelled }
        public float ImpactG { get; private set; }
        public float ImpactSpeedKmh { get; private set; }
        public bool ManualTest { get; private set; }
        public Vector3 IncidentPosition { get; private set; }
        public DateTime IncidentTime { get; private set; }
        public float RemainingSeconds => Mathf.Max(0, _remaining);
        public float minimumRelativeImpactKmh = 10f;
        float _lastImpactSpeed;
        bool _sampleReady;
        float _armedAt;
        public float startupGraceSeconds = 2f;

        [Header("References")]
        public Rigidbody body;
        public RiskConfig config;

        [Header("UI (world-space canvas objects)")]
        public GameObject countdownPanel;
        public TMP_Text countdownText;
        public GameObject dispatchPanel;
        public TMP_Text dispatchText;

        [Header("Detection")]
        [Tooltip("Require a real collision within 0.3 s of the deceleration spike (avoids physics-glitch false alarms).")]
        public bool requireCollision = true;

        [Header("Mock GPS (centre point near your ghat road)")]
        public double baseLatitude = 12.9716;
        public double baseLongitude = 77.5946;

        public State Current { get; private set; } = State.Monitoring;
        public event Action OnCrashDetected;
        public event Action OnSOSCancelled;
        public event Action OnSOSDispatched;

        Vector3 _prevVelocity;
        float _lastCollisionTime = -999f;
        float _remaining;

        void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            _armedAt = Time.time + startupGraceSeconds;
            SetPanels(false, false);
        }

        void OnCollisionEnter(Collision c) {
            if (Current != State.Monitoring) return;
            if (Time.time < _armedAt) return;
            _lastCollisionTime = Time.time;
            Vector3 impact = c.relativeVelocity;
            impact.y = 0f;
            _lastImpactSpeed = impact.magnitude * 3.6f;
        }

        void FixedUpdate()
        {
            if (body == null || config == null) return;

            Vector3 v = body.linearVelocity;
            v.y = 0f;

            if (Time.time < _armedAt)
            {
                _prevVelocity = v;
                _sampleReady = false;
                return;
            }                       // Unity 2022.3 API
            if (Current == State.Monitoring && _sampleReady)
            {
                float prevSpeedKmh = _prevVelocity.magnitude * 3.6f;
                float decelG = (_prevVelocity - v).magnitude / Time.fixedDeltaTime / 9.81f;
                bool recentHit = !requireCollision || ((Time.time - _lastCollisionTime) < 0.3f && _lastImpactSpeed >= minimumRelativeImpactKmh);

                if (prevSpeedKmh >= config.crashMinSpeedKmh && decelG >= config.crashThresholdG && recentHit)
                {
                    ImpactG = decelG; ImpactSpeedKmh = _lastImpactSpeed; ManualTest = false;
                    BeginCountdown();
                }
            }
            _prevVelocity = v; _sampleReady = true;
        }

        void Update()
        {
            if (Current != State.Countdown) return;

            _remaining -= Time.unscaledDeltaTime;
            if (countdownText != null)
                countdownText.text = $"{(ManualTest ? "SOS DEMO TEST" : "CRASH DETECTED")}\nSIMULATED SOS IN {Mathf.CeilToInt(RemainingSeconds)} s\nPress A (Quest) / C (keyboard) to cancel";

            if (CancelPressed()) CancelSOS();
            else if (_remaining <= 0f) Dispatch();
        }

        public void StartCountdown()
        {
            if (Current != State.Monitoring) return;
            ManualTest = true; ImpactG = 0; ImpactSpeedKmh = 0;
            BeginCountdown();
        }

        void BeginCountdown()
        {
            if (Current != State.Monitoring || config == null) return;
            Current = State.Countdown;
            _remaining = Mathf.Max(1f, config.sosCountdownSeconds);
            IncidentPosition = transform.position; IncidentTime = DateTime.UtcNow;
            SetPanels(true, false);
            OnCrashDetected?.Invoke();
        }

        /// <summary>Hook this to the big cancel button (XR ray / button OnClick).</summary>
        public void CancelSOS()
        {
            if (Current != State.Countdown) return;
            Current = State.Cancelled;
            if (dispatchText) dispatchText.text = "SOS CANCELLED\nNo emergency message sent\nPress B / R to restart";
            SetPanels(false, true);
            OnSOSCancelled?.Invoke();
        }

        void Dispatch()
        {
            Current = State.Dispatched;

            Vector3 p = IncidentPosition;
            double lat = baseLatitude + p.z / 111320.0;
            double lon = baseLongitude + p.x / (111320.0 * Math.Cos(baseLatitude * Math.PI / 180.0));

            if (dispatchText != null)
                dispatchText.text = $"SOS SENT (SIMULATED)\nMock GPS: {lat:F5}, {lon:F5}\nUTC: {IncidentTime:HH:mm:ss} | {(ManualTest ? "Manual test" : $"Impact: {ImpactG:F1} g")}\nNo real emergency message sent\nPress B / R to restart";

            SetPanels(false, true);
            OnSOSDispatched?.Invoke();
        }

        /// <summary>Call between scenario runs.</summary>
        public void ResetSOS()
        {
            Current = State.Monitoring;
            _prevVelocity = Vector3.zero; _sampleReady = false; _lastImpactSpeed = 0;
            ImpactG = 0; ImpactSpeedKmh = 0; ManualTest = false; _remaining = 0;
            _lastCollisionTime = -999f;
            _armedAt = Time.time + startupGraceSeconds;
            SetPanels(false, false);
        }

        void SetPanels(bool countdown, bool dispatch)
        {
            if (countdownPanel != null) countdownPanel.SetActive(countdown);
            if (dispatchPanel != null) dispatchPanel.SetActive(dispatch);
        }

        // Desktop/gamepad cancel for testing. Keyboard C, gamepad B/Circle.
        static bool CancelPressed()
        {
            bool pressed = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(KeyCode.C);
#endif
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null) pressed |= Keyboard.current.cKey.wasPressedThisFrame;
            if (Gamepad.current != null) pressed |= Gamepad.current.buttonEast.wasPressedThisFrame;
#endif
            return pressed;
        }
    }
}
