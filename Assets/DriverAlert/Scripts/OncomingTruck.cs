using System;
using UnityEngine;

namespace DriverAlert
{
    /// <summary>
    /// Simple kinematic vehicle that follows waypoints at a fixed speed.
    /// No physics vehicle asset needed (avoids the free VPP 1-vehicle limit).
    /// Give the truck a Collider and a kinematic Rigidbody so the player can collide with it.
    /// </summary>
    public class OncomingTruck : MonoBehaviour
    {
        [Tooltip("Ordered path. Put waypoints at the correct road height; Y is followed.")]
        public Transform[] waypoints;

        [Min(0f)] public float speedKmh = 40f;
        [Min(0f)] public float startDelay = 0f;
        public bool playOnStart = true;
        public bool loopPath = false;
        [Tooltip("Place the truck on waypoint 0 at start.")]
        public bool snapToFirstWaypoint = true;
        [Tooltip("How quickly the truck turns to face its direction of travel.")]
        public float turnSpeed = 5f;

        public bool IsRunning { get; private set; }
        public bool Finished { get; private set; }
        public event Action OnFinished;

        int _index;
        float _delay;

        void Start()
        {
            if (snapToFirstWaypoint && HasPath())
                transform.position = waypoints[0].position;
            if (playOnStart) Begin();
        }

        public void Begin()
        {
            if (!HasPath()) { Debug.LogWarning("OncomingTruck: no waypoints assigned."); return; }
            _index = snapToFirstWaypoint ? 1 : 0;
            _delay = startDelay;
            Finished = false;
            IsRunning = true;
        }

        /// <summary>Reset to the start for a new scenario run.</summary>
        public void Restart()
        {
            if (HasPath()) transform.position = waypoints[0].position;
            Begin();
        }

        public void Stop() { IsRunning = false; }

        void FixedUpdate()
        {
            if (!IsRunning) return;

            if (_delay > 0f) { _delay -= Time.fixedDeltaTime; return; }

            float budget = (speedKmh / 3.6f) * Time.fixedDeltaTime;
            Vector3 before = transform.position;
            Vector3 pos = before;

            while (budget > 0f && _index < waypoints.Length)
            {
                Vector3 to = waypoints[_index].position - pos;
                float d = to.magnitude;
                if (d <= budget) { pos = waypoints[_index].position; budget -= d; _index++; }
                else { pos += to / d * budget; budget = 0f; }
            }

            var rb = GetComponent<Rigidbody>();
            if(rb != null) rb.MovePosition(pos); else transform.position = pos;

            Vector3 move = pos - before;
            move.y = 0f;
            if (move.sqrMagnitude > 1e-6f)
            {
                Quaternion target = Quaternion.LookRotation(move.normalized, Vector3.up);
                var rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * Time.fixedDeltaTime);
                if(rb != null) rb.MoveRotation(rotation); else transform.rotation = rotation;
            }

            if (_index >= waypoints.Length)
            {
                if(loopPath && waypoints.Length>2){_index=1;return;}
                IsRunning = false;
                Finished = true;
                OnFinished?.Invoke();
            }
        }

        bool HasPath() { return waypoints != null && waypoints.Length > 0; }

        void OnDrawGizmos()
        {
            if (!HasPath()) return;
            Gizmos.color = Color.yellow;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;
                Gizmos.DrawSphere(waypoints[i].position, 0.6f);
                if (i > 0 && waypoints[i - 1] != null)
                    Gizmos.DrawLine(waypoints[i - 1].position, waypoints[i].position);
            }
        }
    }
}
