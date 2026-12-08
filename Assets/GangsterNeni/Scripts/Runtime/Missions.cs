using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GangsterNeni
{
    public enum StepType { GoTo, EnterVehicle, Interact, Chase, Deliver, SurviveTimer, PlayCutscene }

    [Serializable]
    public class MissionStep
    {
        public StepType type; public string text; public string placeKey; public double lat, lon; public float radius = 40f, time; public string cutscene; public float addHeat;
    }

    [CreateAssetMenu(menuName = "Gangster Neni/Mission")]
    public class MissionData : ScriptableObject
    {
        public string title = "Cukor"; public string subtitle = "Sugar"; public int reward = 2500; public List<MissionStep> steps = new List<MissionStep>();
    }

    public static class Missions
    {
        public static MissionData Sugar()
        {
            var m = Resources.Load<MissionData>("Missions/Cukor");
            return m ? m : BuildSugar();
        }
        public static MissionData BuildSugar()
        {
            var m = ScriptableObject.CreateInstance<MissionData>(); m.name = "Cukor"; m.title = "CUKOR"; m.subtitle = "\"Sugar\" — Néni needs a kürtőskalács. Now."; m.reward = 2500;
            m.steps.Add(new MissionStep { type = StepType.EnterVehicle, text = "Carjack the ~y~Bravura~w~ (F). Néni is waiting." });
            m.steps.Add(new MissionStep { type = StepType.GoTo, text = "Drive towards the Danube — Margaret Bridge (or F2).", placeKey = "F2", radius = 70f });
            m.steps.Add(new MissionStep { type = StepType.Chase, text = "Snowball ambush! Cops incoming — escape to Parliament (F3).", placeKey = "F3", radius = 90f, addHeat = 2.2f });
            m.steps.Add(new MissionStep { type = StepType.GoTo, text = "Néni says: the market at St Stephen's Basilica (F4).", placeKey = "F4", radius = 60f });
            m.steps.Add(new MissionStep { type = StepType.Interact, text = "Buy a kürtőskalács at the stall (E).", radius = 7f });
            m.steps.Add(new MissionStep { type = StepType.PlayCutscene, cutscene = "chimney", time = 5f, addHeat = 3f });
            m.steps.Add(new MissionStep { type = StepType.Deliver, text = "SUGAR RUSH! Nitro (Shift) over the Chain Bridge to Buda!", lat = 47.49875, lon = 19.04090, radius = 45f });
            m.steps.Add(new MissionStep { type = StepType.Deliver, text = "Bring the kürtőskalács home to Néni at the Cognition × Unity venue (F1).", placeKey = "F1", radius = 60f });
            return m;
        }
    }

    public partial class Game
    {
        public Vector3 stallPos; bool stallBuilt;
        Vector3 HeroPos => hero.car ? hero.car.transform.position : hero.transform.position;
        Vector3 StepPos(MissionStep s)
        {
            if (!string.IsNullOrEmpty(s.placeKey)) foreach (var p in Geo.Places) if (p.key == s.placeKey) return Geo.Flat(p.lat, p.lon);
            return Geo.Flat(s.lat, s.lon);
        }
        float FlatDist(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }

        public IEnumerator RunMission(MissionData m)
        {
            yield return new WaitForSeconds(1.5f);
            Hud.I.Big(m.title, m.subtitle, 4f, Gold); Sfx.Play2D(Sfx.Blip);
            yield return new WaitForSeconds(3f);
            foreach (var s in m.steps)
            {
                Hud.I.objective = s.text?.Replace("~y~", "").Replace("~w~", ""); Sfx.Play2D(Sfx.Blip, 0.5f);
                if (s.addHeat > 0 && s.type != StepType.PlayCutscene) AddHeat(s.addHeat);
                switch (s.type)
                {
                    case StepType.EnterVehicle:
                        objectivePos = bravura ? bravura.transform.position : (Vector3?)null;
                        while (!hero.car) yield return null; break;
                    case StepType.GoTo: case StepType.Chase: case StepType.Deliver:
                        { var target = StepPos(s); objectivePos = target; float ambush = 0;
                          while (FlatDist(HeroPos, target) > s.radius || busy)
                          {
                              if (s.type == StepType.Chase && (ambush -= Time.deltaTime) < 0 && hero.car) { ambush = 2.5f; SnowballAmbush(); }
                              yield return null;
                          } }
                        break;
                    case StepType.Interact:
                        if (!stallBuilt && roads.Nearest(HeroPos, out var rp, out var dir)) { stallBuilt = true; var side = Vector3.Cross(Vector3.up, dir); stallPos = rp + side * 7f + dir * 8f; Props.Market(stallPos, -side, rp.y); }
                        objectivePos = stallPos;
                        while (!(FlatDist(hero.transform.position, stallPos) < s.radius && !hero.car && In.Interact)) { if (hero.car && FlatDist(HeroPos, stallPos) < 25f) Hud.I.objective = "Get out (F) and buy a kürtőskalács at the stall (E)."; yield return null; }
                        money = Mathf.Max(0, money - 3); break;
                    case StepType.SurviveTimer:
                        for (float t = s.time; t > 0; t -= Time.deltaTime) { Hud.I.objective = s.text + "  " + t.ToString("0"); yield return null; } break;
                    case StepType.PlayCutscene: yield return ChimneyCutscene(s); break;
                }
            }
            objectivePos = null; Hud.I.objective = null;
            money += m.reward; Sfx.Play2D(Sfx.Passed, 0.9f);
            Hud.I.Big("MISSION PASSED!", "RESPECT +    $" + m.reward, 6f, Gold);
            yield return new WaitForSeconds(6f);
            Hud.I.Subtitle("Néni: \"Good boy. Now come home for dinner.\"", 4f);
        }

        void SnowballAmbush()
        {
            var tgt = hero.car.transform; Vector3 from = tgt.position + tgt.right * (UnityEngine.Random.value > 0.5f ? 12 : -12) + tgt.forward * 18 + Vector3.up * 2;
            Projectile.Fire(from, ((tgt.position + tgt.forward * 6f + Vector3.up) - from).normalized, false, gameObject, hero.car.rb.linearVelocity * 0.8f);
        }

        IEnumerator ChimneyCutscene(MissionStep s)
        {
            In.Blocked = true; cam.cinematic = true; Hud.I.objective = null;
            var cake = Prim.Shape(PrimitiveType.Cylinder, null, hero.transform.position + hero.transform.forward * 0.6f + Vector3.up * 1.4f, new Vector3(0.18f, 0.35f, 0.18f), Mat.Color(new Color(0.85f, 0.55f, 0.2f)), new Vector3(70, 0, 0), "Kurtos");
            Fx.Particles(cake.transform, Vector3.zero, new Color(1, 0.9f, 0.6f, 0.6f), 40, 0.12f, 0.4f, 1f, true, "Steam");
            Sfx.Play2D(Sfx.Choir, 0.8f);
            Hud.I.Subtitle("Vendor: \"Fahéjas? Cinnamon. Extra sugar. You look like you need it.\"", 2.5f);
            for (float t = 0; t < s.time; t += Time.deltaTime)
            {
                float a = t / s.time * 200f; Vector3 c = hero.transform.position + Vector3.up * 1.4f;
                cam.transform.position = c + Quaternion.Euler(10, a, 0) * new Vector3(0, 0.5f, 3.2f - t * 0.3f);
                cam.transform.rotation = Quaternion.LookRotation(c - cam.transform.position);
                if (t > 2.5f && t - Time.deltaTime <= 2.5f) Hud.I.Subtitle("CJ: \"Ah man... that's the good stuff.\"", 2.5f);
                yield return null;
            }
            Destroy(cake);
            sugarRush = 45f; nitro = 1f; AddHeat(s.addHeat);
            Hud.I.Big("SUGAR RUSH!", "Nitro full · Police: very interested", 3f, new Color(1f, 0.5f, 0.85f));
            In.Blocked = false; cam.cinematic = false; cam.SnapBehind();
            if (bravura && !hero.car && Vector3.Distance(bravura.transform.position, hero.transform.position) < 40f) { } 
        }
    }
}
