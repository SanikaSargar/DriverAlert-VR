using UnityEngine;

namespace DriverAlert
{
    [RequireComponent(typeof(Rigidbody))]
    public class FallbackCar : MonoBehaviour
    {
        public float maxSpeed = 22.2222f;
        public float acceleration = 5f;
        public float braking = 8f;
        public float steeringSpeed = 42f;
        public float roadHeight = 0.02f;

        Rigidbody rb;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();

            rb.useGravity = false;

            rb.constraints =
                RigidbodyConstraints.FreezePositionY |
                RigidbodyConstraints.FreezeRotationX |
                RigidbodyConstraints.FreezeRotationZ;

            rb.interpolation =
                RigidbodyInterpolation.Interpolate;

            rb.collisionDetectionMode =
                CollisionDetectionMode.ContinuousDynamic;

            Vector3 p = rb.position;
            p.y = roadHeight;
            rb.position = p;

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        void FixedUpdate()
        {
            if (rb.isKinematic) return;

            Vector2 input = DemoInput.Drive();

            Vector3 forward = transform.forward;
            Vector3 right = transform.right;

            float speed = Vector3.Dot(
                rb.linearVelocity, forward
            );

            float targetSpeed =
                Mathf.Clamp01(input.y) * maxSpeed;

            float force = Mathf.Clamp(
                (targetSpeed - speed) * 2f,
                -braking,
                acceleration
            );

            if (input.y < -0.1f)
                force = Mathf.Clamp(-speed / Time.fixedDeltaTime, -braking * Mathf.Abs(input.y), braking * Mathf.Abs(input.y));
            else if (input.y < 0.01f)
                force = Mathf.Clamp(-speed / Time.fixedDeltaTime, -1.2f, 1.2f);

            rb.AddForce(
                forward * force,
                ForceMode.Acceleration
            );

            rb.AddForce(
                -right * Vector3.Dot(rb.linearVelocity, right) * 5f,
                ForceMode.Acceleration
            );

            float steerFactor =
                Mathf.Clamp01(Mathf.Abs(speed) / 3f);

            float turn =
                input.x * Mathf.Lerp(steeringSpeed, 14f, Mathf.Clamp01(Mathf.Abs(speed) / maxSpeed)) *
                steerFactor * Time.fixedDeltaTime;

            rb.MoveRotation(
                rb.rotation *
                Quaternion.Euler(0f, turn, 0f)
            );
        }
    }
}
