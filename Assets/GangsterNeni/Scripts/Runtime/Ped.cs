using UnityEngine;

namespace GangsterNeni
{
    public class Ped : MonoBehaviour
    {
        public bool isCop; Rigidbody rb; Vector3 dest; float knocked, think; CharacterController cc;
        static readonly string[] quips = { "Jaj, a kabátom!", "Hé! Ez új volt!", "Anyád tudja, mit csinálsz?", "Hívom a rendőrséget!", "Ouch! Very traditional." };
        public static string Quip() => quips[Random.Range(0, quips.Length)];

        public static Ped Create(Vector3 pos, bool cop = false)
        {
            var go = new GameObject(cop ? "Cop" : "Ped"); go.transform.position = pos; go.layer = Layers.Ped;
            var p = go.AddComponent<Ped>(); p.isCop = cop;
            Color coat = cop ? new Color(0.1f, 0.15f, 0.35f) : Color.HSVToRGB(Random.value, 0.5f, 0.5f);
            Prim.Shape(PrimitiveType.Capsule, go.transform, Vector3.up * 0.9f, new Vector3(0.5f, 0.75f, 0.4f), Mat.Color(coat), default, "Body");
            Prim.Shape(PrimitiveType.Sphere, go.transform, Vector3.up * 1.7f, Vector3.one * 0.28f, Mat.Color(new Color(0.9f, 0.75f, 0.62f)), default, "Head");
            Prim.Shape(PrimitiveType.Cylinder, go.transform, Vector3.up * 1.88f, new Vector3(0.3f, 0.06f, 0.3f), Mat.Color(cop ? Color.black : Color.HSVToRGB(Random.value, 0.6f, 0.7f)), default, "Hat");
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            var cap = go.AddComponent<CapsuleCollider>(); cap.center = Vector3.up * 0.9f; cap.height = 1.8f; cap.radius = 0.3f;
            p.rb = go.AddComponent<Rigidbody>(); p.rb.mass = 70; p.rb.constraints = RigidbodyConstraints.FreezeRotation; p.rb.interpolation = RigidbodyInterpolation.Interpolate;
            p.dest = pos;
            return p;
        }
        public void Knock(Vector3 v)
        {
            knocked = 3f; rb.constraints = RigidbodyConstraints.None; rb.AddForce(v + Vector3.up * 4, ForceMode.VelocityChange); rb.AddTorque(Random.insideUnitSphere * 10, ForceMode.VelocityChange);
        }
        void FixedUpdate()
        {
            if (knocked > 0) { knocked -= Time.fixedDeltaTime; if (knocked <= 0) { rb.constraints = RigidbodyConstraints.FreezeRotation; transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0); } return; }
            think -= Time.fixedDeltaTime;
            if (think < 0) { think = Random.Range(2f, 6f); dest = transform.position + new Vector3(Random.Range(-8f, 8f), 0, Random.Range(-8f, 8f)); }
            Vector3 to = dest - transform.position; to.y = 0;
            if (isCop && Hero.I && Game.I && Game.I.Wanted > 0) { to = Hero.I.transform.position - transform.position; to.y = 0; }
            if (to.magnitude > 0.5f) { var v = to.normalized * (isCop ? 3.5f : 1.3f); rb.linearVelocity = new Vector3(v.x, rb.linearVelocity.y, v.z); transform.rotation = Quaternion.LookRotation(to); }
            if (transform.position.y < -80) Destroy(gameObject);
        }
        void OnCollisionEnter(Collision c)
        {
            var car = c.collider.GetComponentInParent<ArcadeCar>();
            if (car && c.relativeVelocity.magnitude > 5f) { Knock(c.relativeVelocity * 0.6f); Sfx.Play(Sfx.Thud, transform.position); if (car.playerDriven) { Game.I?.AddHeat(isCop ? 2f : 0.8f); Hud.I?.Subtitle(Quip(), 1.5f); } }
        }
    }
}
