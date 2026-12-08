using System.Collections;
using UnityEngine;

namespace GangsterNeni
{
    // Hands-free demo run (F11 or Tools > Gangster Neni > Play Auto Demo): plays the "Cukor" mission end to end.
    public partial class Game
    {
        bool autoStarted;

        IEnumerator AutoDrive(float secs, Vector3? target = null, bool nitroOn = false)
        {
            In.AutoOn = true; In.AutoNitro = nitroOn; float stuck = 0;
            for (float t = 0; t < secs; t += Time.deltaTime)
            {
                if (!hero || !hero.car) break;
                hero.car.health = 100f;
                var c = hero.car.transform;
                if (target.HasValue && FlatDist(c.position, target.Value) < 30f) break;
                stuck = hero.car.rb.linearVelocity.magnitude < 3f ? stuck + Time.deltaTime : 0;
                if (stuck > 1.5f)
                {
                    stuck = 0; Vector3 dir = target.HasValue ? target.Value - c.position : c.forward; dir.y = 0; dir.Normalize();
                    Vector3 hop = c.position + dir * 30f; float hy = c.position.y;
                    if (roads && roads.Nearest(hop, out var hp, out _) && FlatDist(hp, hop) < 25f) hy = hp.y;
                    hero.car.Place(new Vector3(hop.x, hy + 1.5f, hop.z), Quaternion.LookRotation(dir));
                    yield return null; continue;
                }
                Vector3 aim;
                if (target.HasValue) aim = target.Value;
                else if (roads && roads.Nearest(c.position + c.forward * 25f, out var p, out var d)) aim = p + (Vector3.Dot(d, c.forward) < 0 ? -d : d) * 10f;
                else aim = c.position + c.forward * 20f;
                Vector3 to = aim - c.position; to.y = 0;
                float ang = Vector3.SignedAngle(Vector3.ProjectOnPlane(c.forward, Vector3.up), to, Vector3.up);
                In.AutoSteer = Mathf.Clamp(ang / 35f, -1f, 1f);
                In.AutoThrottle = Mathf.Abs(ang) > 70f ? 0.4f : 1f;
                yield return null;
            }
            In.AutoThrottle = 0; In.AutoSteer = 0; In.AutoNitro = false;
        }

        IEnumerator WaitTravel(int i) { yield return FastTravel(i); while (busy) yield return null; }

        IEnumerator AutoPilot()
        {
            Hud.I.Subtitle("AUTO DEMO", 2f);
            yield return new WaitForSeconds(4f);
            if (!hero.car && bravura) { bravura.aiDriven = false; hero.Enter(bravura); }
            yield return AutoDrive(7f);
            yield return WaitTravel(1); yield return AutoDrive(4f);
            yield return WaitTravel(2); yield return AutoDrive(5f);
            yield return WaitTravel(3); yield return AutoDrive(1.5f);
            In.AutoThrottle = 0; In.AutoOn = false;
            for (float t = 0; t < 5f && !stallBuilt; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1.5f);
            var car = hero.car; if (car) hero.Exit();
            if (stallBuilt)
            {
                hero.cc.enabled = false; Vector3 off = HeroPos - stallPos; off.y = 0;
                hero.transform.position = stallPos + (off.sqrMagnitude > 0.1f ? off.normalized : Vector3.forward) * 3f + Vector3.up * 0.5f;
                hero.cc.enabled = true;
            }
            yield return new WaitForSeconds(1f);
            In.AutoInteract = true; yield return null; yield return null; In.AutoInteract = false;
            yield return new WaitForSeconds(0.5f);
            while (In.Blocked) yield return null;
            yield return new WaitForSeconds(0.5f);
            if (car && !hero.car) hero.Enter(car);
            nitro = Mathf.Max(nitro, 1f);
            yield return WaitTravel(4);
            Vector3 goal = Geo.Flat(47.49875, 19.04090);
            if (hero.car && roads && roads.Nearest(Geo.Flat(47.49905, 19.04560), out var bp, out var bd))
            {
                Vector3 g = goal - bp; g.y = 0;
                if (Vector3.Dot(bd, g) < 0) bd = -bd;
                hero.car.Place(bp + Vector3.up * 1.2f, Quaternion.LookRotation(bd));
            }
            yield return AutoDrive(16f, goal, true);
            yield return WaitTravel(0);
            yield return AutoDrive(8f, Geo.Flat(Geo.Places[0].lat, Geo.Places[0].lon), true);
            In.AutoOn = false;
        }
    }
}
