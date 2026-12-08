using UnityEngine;

namespace GangsterNeni
{
    // Arcade raycast-suspension car. No WheelColliders. Strong grip, easy handbrake drift.
    [RequireComponent(typeof(Rigidbody))]
    public class ArcadeCar : MonoBehaviour
    {
        public string modelName = "Bravura";
        public float maxSpeed = 38f, accel = 16f, reverseSpeed = 10f, steerRate = 2.2f, grip = 9f, driftGrip = 1.6f;
        public float rideHeight = 0.55f, spring = 38000f, damper = 4200f, wheelBase = 2.6f, track = 1.6f;
        public bool isPolice, playerDriven, aiDriven;
        public float throttle, steer; public bool handbrake, nitro;
        public float health = 100f;
        public Transform[] wheels = new Transform[4];
        public Transform body;
        public Rigidbody rb;
        public bool grounded;
        float upsideTimer, fireTimer = -1; bool exploded;
        public ParticleSystem smoke, fire;
        public AudioSource engine;
        public System.Action<ArcadeCar, Collision> onHit;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.mass = 1200; rb.linearDamping = 0.05f; rb.angularDamping = 2.5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.centerOfMass = new Vector3(0, -0.35f, 0.1f);
        }

        Vector3[] Corners => new[] {
            new Vector3(-track / 2, 0, wheelBase / 2), new Vector3(track / 2, 0, wheelBase / 2),
            new Vector3(-track / 2, 0, -wheelBase / 2), new Vector3(track / 2, 0, -wheelBase / 2) };

        void FixedUpdate()
        {
            if (exploded) return;
            int mask = Layers.DriveMask & ~(1 << Layers.Vehicle);
            int groundedCount = 0; var corners = Corners;
            float susLen = rideHeight + 0.5f;
            for (int i = 0; i < 4; i++)
            {
                var origin = transform.TransformPoint(corners[i] + Vector3.up * 0.4f);
                if (Physics.Raycast(origin, -transform.up, out var hit, susLen + 0.4f, mask, QueryTriggerInteraction.Ignore))
                {
                    groundedCount++;
                    float compression = (susLen + 0.4f) - hit.distance;
                    float vel = Vector3.Dot(rb.GetPointVelocity(origin), transform.up);
                    float force = Mathf.Max(0, compression * spring - vel * damper);
                    rb.AddForceAtPosition(transform.up * force, origin);
                    if (wheels[i]) wheels[i].position = hit.point + transform.up * 0.36f;
                }
                else if (wheels[i]) wheels[i].position = origin - transform.up * (susLen + 0.04f);
            }
            grounded = groundedCount >= 2;
            var lv = transform.InverseTransformDirection(rb.linearVelocity);
            float top = maxSpeed * (nitro ? 1.5f : 1f) * (Game.I && Game.I.sugarRush > 0 ? 1.3f : 1f);
            if (grounded)
            {
                // engine
                float target = throttle >= 0 ? throttle * top : throttle * reverseSpeed;
                if (throttle < -0.1f && lv.z > 1f) lv.z = Mathf.MoveTowards(lv.z, 0, 30f * Time.fixedDeltaTime); // brake
                else if (Mathf.Abs(throttle) > 0.05f) lv.z = Mathf.MoveTowards(lv.z, target, accel * (nitro ? 2f : 1f) * Time.fixedDeltaTime);
                else lv.z = Mathf.MoveTowards(lv.z, 0, 4f * Time.fixedDeltaTime);
                if (handbrake) lv.z = Mathf.MoveTowards(lv.z, 0, 8f * Time.fixedDeltaTime);
                // lateral grip
                float g = handbrake ? driftGrip : grip;
                lv.x = Mathf.MoveTowards(lv.x, 0, g * Time.fixedDeltaTime * Mathf.Max(4f, Mathf.Abs(lv.x)));
                rb.linearVelocity = transform.TransformDirection(lv);
                // steering (yaw rate scales with speed)
                float speedF = Mathf.Clamp(lv.z / 8f, -1f, 1f);
                float yaw = steer * steerRate * speedF * (handbrake ? 1.5f : 1f) * Mathf.Lerp(1f, 0.55f, Mathf.Abs(lv.z) / top);
                var av = transform.InverseTransformDirection(rb.angularVelocity);
                av.y = Mathf.Lerp(av.y, yaw, 8f * Time.fixedDeltaTime);
                rb.angularVelocity = transform.TransformDirection(av);
                rb.AddForce(-transform.up * lv.z * lv.z * 2f); // downforce
            }
            else
            {
                rb.AddForce(Physics.gravity * 0.6f, ForceMode.Acceleration); // a bit snappier landing
                // air control: keep upright
                var up = Vector3.Cross(transform.up, Vector3.up);
                rb.AddTorque(up * 6000f);
            }
            // upright assist
            var tilt = Vector3.Cross(transform.up, Vector3.up);
            rb.AddTorque(tilt * 9000f);
        }

        void Update()
        {
            if (exploded) return;
            if (Vector3.Dot(transform.up, Vector3.up) < 0.2f) upsideTimer += Time.deltaTime; else upsideTimer = 0;
            if (upsideTimer > 3f) { upsideTimer = 0; ResetToRoad(); }
            if (transform.position.y < -60f) ResetToRoad();
            if (engine) { engine.pitch = 0.6f + Mathf.Abs(Vector3.Dot(rb.linearVelocity, transform.forward)) / maxSpeed * 1.4f; engine.volume = playerDriven ? 0.25f : 0.12f; }
            if (smoke) { var em = smoke.emission; em.rateOverTime = health < 40 ? 30 : (modelName == "Bravura" && playerDriven ? 6 : 0); }
            if (health <= 0 && fireTimer < 0) { fireTimer = 5f; if (fire) fire.Play(); }
            if (fireTimer > 0) { fireTimer -= Time.deltaTime; if (fireTimer <= 0) Explode(); }
        }

        public void ResetToRoad()
        {
            if (RoadNetwork.I && RoadNetwork.I.Nearest(transform.position, out var p, out var dir))
            {
                if (Vector3.Dot(dir, transform.forward) < 0) dir = -dir;
                Place(p + Vector3.up * 1.2f, Quaternion.LookRotation(dir));
            }
        }
        public void Place(Vector3 pos, Quaternion rot)
        {
            rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
            rb.position = pos; rb.rotation = rot; transform.SetPositionAndRotation(pos, rot);
            Physics.SyncTransforms();
        }

        void OnCollisionEnter(Collision c)
        {
            float imp = c.relativeVelocity.magnitude;
            if (imp > 8f) { health -= (imp - 8f) * 1.5f; if (body) body.localScale = Vector3.Scale(body.localScale, new Vector3(1, 1 - Mathf.Min(0.02f, imp * 0.0008f), 1)); }
            onHit?.Invoke(this, c);
        }

        public void Explode()
        {
            if (exploded) return; exploded = true;
            Fx.Explosion(transform.position, new Color(1f, 0.5f, 0.1f));
            rb.AddForce(Vector3.up * 8000f, ForceMode.Impulse);
            foreach (var r in GetComponentsInChildren<Renderer>()) if (r.sharedMaterial) r.material.color = Color.black * 0.2f;
            if (playerDriven && Game.I) Game.I.OnPlayerCarExploded(this);
            Destroy(gameObject, 8f);
        }
        public float Speed => rb ? rb.linearVelocity.magnitude : 0;
    }
}
