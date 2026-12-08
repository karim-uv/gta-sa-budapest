using UnityEngine;

namespace GangsterNeni
{
    public class Projectile : MonoBehaviour
    {
        public bool cake; public GameObject owner; float life = 6f; bool done;
        public static void Fire(Vector3 pos, Vector3 dir, bool cake, GameObject owner, Vector3 inherit = default)
        {
            var go = cake
                ? Prim.Shape(PrimitiveType.Cylinder, null, pos, new Vector3(0.35f, 0.6f, 0.35f), Mat.Color(new Color(0.85f, 0.55f, 0.2f)), new Vector3(90, 0, 0), "ChimneyCake")
                : Prim.Shape(PrimitiveType.Sphere, null, pos, Vector3.one * 0.35f, Mat.Color(Color.white, 0.1f), default, "Snowball");
            go.transform.position = pos; go.transform.rotation = Quaternion.LookRotation(dir) * (cake ? Quaternion.Euler(90, 0, 0) : Quaternion.identity);
            go.layer = Layers.Ped;
            var rb = go.AddComponent<Rigidbody>(); rb.mass = cake ? 3f : 0.3f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = inherit + dir * (cake ? 32f : 45f);
            var p = go.AddComponent<Projectile>(); p.cake = cake; p.owner = owner;
            foreach (var c in owner.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(go.GetComponent<Collider>(), c);
            Sfx.Play(Sfx.Throw, pos, 0.8f);
            if (cake) Fx.Particles(go.transform, Vector3.zero, new Color(1f, 0.8f, 0.5f, 0.7f), 60, 0.25f, 0.2f, 0.6f, false, "Sugar");
        }
        void Update() { life -= Time.deltaTime; if (life < 0) Destroy(gameObject); }
        void OnCollisionEnter(Collision c)
        {
            if (done) return; done = true;
            Vector3 p = c.GetContact(0).point;
            if (cake) { Fx.Explosion(p, new Color(1f, 0.6f, 0.2f)); Fx.Burst(p, new Color(0.95f, 0.8f, 0.5f), 80, 0.3f, 8f, 1.5f); CamRig.I?.Shake(0.6f); }
            else { Fx.Burst(p, Color.white, 40, 0.18f, 5f, 0.8f); Sfx.Play(Sfx.Thud, p, 0.5f); }
            var car = c.collider.GetComponentInParent<ArcadeCar>();
            if (car) { car.health -= cake ? 60 : 4; if (car.isPolice) Game.I?.AddHeat(cake ? 2f : 0.6f); car.rb.AddForce(c.relativeVelocity * -0.2f * (cake ? 50 : 3), ForceMode.Impulse); }
            var ped = c.collider.GetComponentInParent<Ped>();
            if (ped) { ped.Knock(GetComponent<Rigidbody>().linearVelocity.normalized * (cake ? 14 : 5)); Game.I?.AddHeat(ped.isCop ? 1f : 0.35f); Hud.I?.Subtitle(Ped.Quip(), 1.5f); }
            Destroy(gameObject, 0.05f);
        }
    }
}
