using UnityEngine;

namespace DriverAlert
{
    /// <summary>
    /// In-engine replacement for the phone's GPS + IMU telemetry.
    /// Attach to BOTH the player car and the oncoming truck.
    /// </summary>
    [DisallowMultipleComponent]
    public class Telemetry : MonoBehaviour
    {
        [Tooltip("Optional. If empty, searched on this object and its parents. Kinematic/missing bodies fall back to position differencing.")]
        public Rigidbody body;

        [Tooltip("Seconds between telemetry samples (like the GPS polling interval).")]
        [Min(0.02f)] public float sampleInterval = 0.1f;

        [Min(0.1f)] public float vehicleLength = 4.5f;
        [Min(0.1f)] public float vehicleWidth = 1.8f;
        public bool HasFreshSample => _sampled && Time.time-_sampleTime <= Mathf.Max(0.5f, sampleInterval*3);
        bool _sampled; float _sampleTime;
        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }
        public float SpeedMs => Velocity.magnitude;
        public float SpeedKmh => SpeedMs * 3.6f;
        /// <summary>Compass-style heading in degrees (0 = world +Z, 90 = world +X).</summary>
        public float HeadingDeg { get; private set; }

        float _timer;
        Vector3 _lastPos;

        void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            if (body == null) body = GetComponentInParent<Rigidbody>();
        }

        public void ResetSample() { Position = _lastPos = transform.position; Velocity = Vector3.zero; _timer=0; _sampled=false; }
        void Start()
        {
            Position = _lastPos = transform.position;
            HeadingDeg = transform.eulerAngles.y;
        }

        void Update()
        {
            _timer += Time.deltaTime;
            if (_timer < sampleInterval) return;
            Sample(_timer);
            _timer = 0f;
        }

        void Sample(float dt)
        {
            _sampled=true; _sampleTime=Time.time;
            Vector3 pos = transform.position;

            if (body != null && !body.isKinematic)
                Velocity = body.linearVelocity;               // Unity 2022.3 API
            else if (dt > 0f)
                Velocity = (pos - _lastPos) / dt;       // kinematic truck

            Position = pos;
            _lastPos = pos;

            Vector3 flat = new Vector3(Velocity.x, 0f, Velocity.z);
            HeadingDeg = flat.magnitude > 0.5f
                ? Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg
                : transform.eulerAngles.y;
            if (HeadingDeg < 0f) HeadingDeg += 360f;
        }
    }
}
