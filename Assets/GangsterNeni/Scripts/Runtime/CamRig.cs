using UnityEngine;

namespace GangsterNeni
{
    public class CamRig : MonoBehaviour
    {
        public static CamRig I;
        public Transform target; public Camera cam;
        public float yaw, pitch = 12f, dist = 7f, height = 2.2f, baseFov = 62f;
        public bool cinematic; float shake; float mouseIdle;
        void Awake() { I = this; cam = GetComponent<Camera>(); }
        public void Shake(float a) { shake = Mathf.Max(shake, a); }
        void LateUpdate()
        {
            if (cinematic || !target) return;
            var car = target.GetComponent<ArcadeCar>();
            Vector2 look = In.Look;
            if (look.sqrMagnitude > 0.0001f) { yaw += look.x; pitch = Mathf.Clamp(pitch - look.y, -10f, 60f); mouseIdle = 0; } else mouseIdle += Time.deltaTime;
            float d = dist, h = height, fovT = baseFov;
            if (car)
            {
                d = 8.5f; h = 2.6f;
                float spd = car.Speed; fovT = baseFov + Mathf.Clamp01(spd / 40f) * 14f + (car.nitro ? 10f : 0f);
                if (mouseIdle > 1.2f && spd > 3f)
                {
                    float targetYaw = Quaternion.LookRotation(car.rb.linearVelocity.sqrMagnitude > 4 ? car.rb.linearVelocity : target.forward).eulerAngles.y;
                    yaw = Mathf.LerpAngle(yaw, targetYaw, Time.deltaTime * 3f); pitch = Mathf.Lerp(pitch, 10f, Time.deltaTime * 2f);
                }
            }
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovT, Time.deltaTime * 4f);
            var rot = Quaternion.Euler(pitch, yaw, 0);
            Vector3 pivot = target.position + Vector3.up * h;
            Vector3 want = pivot - rot * Vector3.forward * d;
            if (Physics.SphereCast(pivot, 0.3f, want - pivot, out var hit, d, (1 << Layers.Walls) | (1 << Layers.Roads)))
                want = pivot + (want - pivot).normalized * Mathf.Max(1.5f, hit.distance - 0.2f);
            transform.position = Vector3.Lerp(transform.position, want, Time.deltaTime * 12f);
            transform.rotation = Quaternion.LookRotation(pivot - transform.position);
            if (shake > 0) { transform.position += Random.insideUnitSphere * shake * 0.3f; shake = Mathf.Max(0, shake - Time.deltaTime * 2f); }
        }
        public void SnapBehind()
        {
            if (!target) return; yaw = target.eulerAngles.y; pitch = 12f;
            var rot = Quaternion.Euler(pitch, yaw, 0); Vector3 pivot = target.position + Vector3.up * height;
            transform.position = pivot - rot * Vector3.forward * dist; transform.rotation = Quaternion.LookRotation(pivot - transform.position);
        }
    }
}
