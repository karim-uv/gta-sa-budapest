using UnityEngine;

namespace GangsterNeni
{
    // Original CJ-style hero built from primitives: white tank top, blue jeans, bandana.
    public class Hero : MonoBehaviour
    {
        public static Hero I;
        public ArcadeCar car; public CharacterController cc;
        public float walk = 3.2f, run = 7f, health = 100f; float vy; Transform model, legL, legR, armL, armR; float animT;
        public int weapon; public static readonly string[] Weapons = { "Fists", "Snowball Launcher", "Kürtőskalács Bazooka" };
        float fireCd;

        public static Hero Create(Vector3 pos)
        {
            var go = new GameObject("Hero"); go.layer = Layers.Player; go.transform.position = pos;
            var h = go.AddComponent<Hero>(); h.cc = go.AddComponent<CharacterController>(); h.cc.height = 1.8f; h.cc.radius = 0.35f; h.cc.center = Vector3.up * 0.9f;
            var m = new GameObject("Model").transform; m.SetParent(go.transform, false); h.model = m;
            var skin = Mat.Color(new Color(0.36f, 0.22f, 0.14f)); var white = Mat.Color(new Color(0.95f, 0.95f, 0.92f)); var jeans = Mat.Color(new Color(0.18f, 0.27f, 0.5f));
            var green = Mat.Color(new Color(0.1f, 0.45f, 0.15f)); var black = Mat.Color(new Color(0.05f, 0.05f, 0.05f));
            Prim.Shape(PrimitiveType.Cube, m, new Vector3(0, 1.2f, 0), new Vector3(0.5f, 0.6f, 0.28f), white, default, "Torso");
            Prim.Shape(PrimitiveType.Sphere, m, new Vector3(0, 1.68f, 0), new Vector3(0.3f, 0.34f, 0.3f), skin, default, "Head");
            Prim.Shape(PrimitiveType.Cube, m, new Vector3(0, 1.82f, 0), new Vector3(0.31f, 0.1f, 0.31f), green, default, "Bandana");
            Prim.Shape(PrimitiveType.Cube, m, new Vector3(0, 1.66f, 0.15f), new Vector3(0.22f, 0.05f, 0.02f), black, default, "Shades");
            h.legL = Limb(m, new Vector3(-0.13f, 0.9f, 0), jeans, 0.9f); h.legR = Limb(m, new Vector3(0.13f, 0.9f, 0), jeans, 0.9f);
            h.armL = Limb(m, new Vector3(-0.33f, 1.48f, 0), skin, 0.65f); h.armR = Limb(m, new Vector3(0.33f, 1.48f, 0), skin, 0.65f);
            foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
            I = h; return h;
        }
        static Transform Limb(Transform p, Vector3 pivot, Material mat, float len)
        {
            var piv = new GameObject("Limb").transform; piv.SetParent(p, false); piv.localPosition = pivot;
            Prim.Shape(PrimitiveType.Cube, piv, new Vector3(0, -len / 2, 0), new Vector3(0.16f, len, 0.18f), mat);
            return piv;
        }

        void Update()
        {
            if (car) { DriveCar(); return; }
            var cam = CamRig.I ? CamRig.I.transform : Camera.main.transform;
            Vector2 mv = In.Move; Vector3 fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized; Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 dir = Vector3.ClampMagnitude(fwd * mv.y + right * mv.x, 1f);
            float spd = (In.Sprint ? run : walk) * (Game.I && Game.I.sugarRush > 0 ? 1.6f : 1f);
            if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 12f);
            if (cc.isGrounded) { vy = -2f; if (In.Jump) vy = 5.5f; } else vy += Physics.gravity.y * Time.deltaTime;
            cc.Move((dir * spd + Vector3.up * vy) * Time.deltaTime);
            if (transform.position.y < -80f) Game.I?.Rescue();
            animT += dir.magnitude * spd * Time.deltaTime * 2.2f; float s = Mathf.Sin(animT) * 40f * Mathf.Clamp01(dir.magnitude);
            legL.localRotation = Quaternion.Euler(s, 0, 0); legR.localRotation = Quaternion.Euler(-s, 0, 0); armL.localRotation = Quaternion.Euler(-s, 0, 0); armR.localRotation = Quaternion.Euler(s, 0, 0);
            if (In.EnterExit) TryEnter();
            if (In.WeaponSwitch) { weapon = (weapon + 1) % Weapons.Length; Hud.I?.Subtitle(Weapons[weapon], 1.5f); }
            fireCd -= Time.deltaTime;
            if (In.Fire && fireCd <= 0) Shoot(cam.forward);
        }

        void Shoot(Vector3 aim)
        {
            if (weapon == 0) { Punch(); return; }
            fireCd = weapon == 1 ? 0.25f : 1.2f;
            Vector3 o = transform.position + Vector3.up * 1.5f + transform.forward * 0.6f;
            Projectile.Fire(o, (aim + Vector3.up * 0.08f).normalized, weapon == 2, gameObject);
        }
        void Punch()
        {
            fireCd = 0.4f; Sfx.Play(Sfx.Thud, transform.position, 0.6f);
            foreach (var c in Physics.OverlapSphere(transform.position + transform.forward + Vector3.up, 0.9f))
            { var p = c.GetComponentInParent<Ped>(); if (p) { p.Knock(transform.forward * 6f); Game.I?.AddHeat(0.5f); } }
        }

        void TryEnter()
        {
            ArcadeCar best = null; float bd = 5f;
            foreach (var c in FindObjectsByType<ArcadeCar>(FindObjectsSortMode.None)) { float d = Vector3.Distance(c.transform.position, transform.position); if (d < bd && c.health > 0) { bd = d; best = c; } }
            if (!best) return;
            if (best.aiDriven) { best.aiDriven = false; var ai = best.GetComponent<CarAI>(); if (ai) { ai.Eject(); Destroy(ai); } else Ped.Create(best.transform.position - best.transform.right * 2.2f + Vector3.up * 0.3f, best.isPolice).Knock(-best.transform.right * 4f); Hud.I?.Subtitle(best.isPolice ? "Rendőrautó? Bold move." : "Bocsánat! Just borrowing it.", 2f); Game.I?.AddHeat(best.isPolice ? 2f : 1f); }
            Enter(best);
        }
        public void Enter(ArcadeCar c)
        {
            car = c; car.playerDriven = true; cc.enabled = false; model.gameObject.SetActive(false);
            transform.SetParent(car.transform, false); transform.localPosition = Vector3.up * 0.5f;
            if (CamRig.I) CamRig.I.target = car.transform; Radio.I?.SetOn(true); Sfx.Play(Sfx.Click, car.transform.position);
            Game.I?.OnEnteredCar(car);
        }
        public void Exit()
        {
            if (!car) return; var c = car; car.playerDriven = false; c.throttle = 0; c.steer = 0; c.handbrake = true; car = null;
            transform.SetParent(null); transform.position = c.transform.position - c.transform.right * 2f + Vector3.up * 0.5f; transform.rotation = Quaternion.LookRotation(c.transform.forward);
            cc.enabled = true; model.gameObject.SetActive(true); if (CamRig.I) CamRig.I.target = transform; Radio.I?.SetOn(false);
        }
        void DriveCar()
        {
            car.throttle = In.Throttle; car.steer = In.Steer; car.handbrake = In.Handbrake; car.nitro = In.Sprint && Game.I && Game.I.nitro > 0;
            if (car.nitro) Game.I.nitro = Mathf.Max(0, Game.I.nitro - Time.deltaTime * 0.25f);
            if (In.Reset) car.ResetToRoad();
            if (In.Horn && Time.frameCount % 20 == 0) Sfx.Play(Sfx.Horn, car.transform.position, 0.7f);
            fireCd -= Time.deltaTime;
            if (In.Fire && fireCd <= 0) { fireCd = 0.3f; Projectile.Fire(car.transform.position + Vector3.up * 1.6f + car.transform.forward * 2.5f, (CamRig.I.transform.forward + Vector3.up * 0.05f).normalized, false, car.gameObject, car.rb.linearVelocity); }
            if (In.EnterExit && car.Speed < 6f) Exit();
        }
    }
}
