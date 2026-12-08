using UnityEngine;

namespace GangsterNeni
{
    // Traffic + police driver. Police chase the player; traffic follows nearest road direction.
    public class CarAI : MonoBehaviour
    {
        ArcadeCar car; public bool chase; float stuck; Vector3 lastPos; float sirenT; AudioSource siren; Light red, blue;
        void Start()
        {
            car = GetComponent<ArcadeCar>(); car.aiDriven = true; lastPos = transform.position;
            if (car.isPolice)
            {
                siren = gameObject.AddComponent<AudioSource>(); siren.clip = Sfx.Siren; siren.loop = true; siren.spatialBlend = 1; siren.minDistance = 10; siren.volume = 0.5f;
                red = MakeLight(new Vector3(-0.4f, 1.7f, 0), Color.red); blue = MakeLight(new Vector3(0.4f, 1.7f, 0), Color.blue);
            }
        }
        Light MakeLight(Vector3 lp, Color c)
        {
            var l = new GameObject("Beacon").AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.localPosition = lp; l.type = LightType.Point; l.range = 12; l.color = c; l.intensity = 0; return l;
        }
        public void Eject()
        {
            var p = Ped.Create(transform.position - transform.right * 2.2f + Vector3.up * 0.3f, car && car.isPolice);
            p.Knock(-transform.right * 4f);
        }
        void FixedUpdate()
        {
            if (!car || car.playerDriven || car.health <= 0) { if (car) { car.throttle = 0; } return; }
            Vector3 target;
            bool chasing = car.isPolice && Game.I && Game.I.Wanted > 0 && Hero.I;
            if (chasing)
            {
                Vector3 hp = Hero.I.car ? Hero.I.car.transform.position : Hero.I.transform.position;
                target = hp;
                if (siren && !siren.isPlaying) siren.Play();
            }
            else
            {
                if (siren && siren.isPlaying) siren.Stop();
                if (RoadNetwork.I && RoadNetwork.I.Nearest(transform.position + transform.forward * 12f, out var p, out var dir, false))
                { if (Vector3.Dot(dir, transform.forward) < 0) dir = -dir; target = p + dir * 10f + Vector3.Cross(Vector3.up, dir) * 2f; }
                else target = transform.position + transform.forward * 10f;
            }
            Vector3 local = transform.InverseTransformPoint(target);
            float ang = Mathf.Atan2(local.x, local.z);
            car.steer = Mathf.Clamp(ang * 1.8f, -1, 1);
            float dist = local.magnitude;
            float want = chasing ? (dist > 12 ? 1f : 0.5f) : 0.45f;
            if (!chasing && car.Speed > 12f) want = 0f;
            car.throttle = want * (Mathf.Abs(ang) > 1.2f ? 0.4f : 1f);
            car.handbrake = chasing && Mathf.Abs(ang) > 1.0f && car.Speed > 12f;
            car.maxSpeed = chasing ? 34f : 16f;
            stuck = (transform.position - lastPos).magnitude < 0.05f && Mathf.Abs(car.throttle) > 0.1f ? stuck + Time.fixedDeltaTime : 0; lastPos = transform.position;
            if (stuck > 3f) { stuck = 0; car.ResetToRoad(); }
        }
        void Update()
        {
            if (!red) return; sirenT += Time.deltaTime * 6f; bool on = siren && siren.isPlaying;
            red.intensity = on && Mathf.Sin(sirenT) > 0 ? 6 : 0; blue.intensity = on && Mathf.Sin(sirenT) <= 0 ? 6 : 0;
        }
    }
}
