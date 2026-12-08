using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GangsterNeni
{
    public partial class Game
    {
        public static readonly Color Gold = new Color(0.95f, 0.75f, 0.2f);
        public ArcadeCar bravura;

        IEnumerator Wrap(IEnumerator e, System.Action done) { yield return e; done(); }

        IEnumerator Intro()
        {
            var puzl = Geo.Places[0];
            Vector3 spot = Geo.Flat(puzl.lat, puzl.lon), look = Geo.Flat(puzl.lookLat, puzl.lookLon);
            cam.cinematic = true; Hud.I.fade = 1;
            Hud.I.Big("GANGSTER NÉNI", "Budapest · 8 December · 16:20", 7f, Gold);
            bool ready = false; StartCoroutine(Wrap(roads.PrepareArea(spot, 260), () => ready = true));
            float t = 0, dur = 10f;
            Vector3 from = spot + new Vector3(-500, 1900, -1100), to = spot + new Vector3(-55, 50, -75);
            while (t < dur || (!ready && t < 40f))
            {
                t += Time.deltaTime; float a = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / dur));
                cam.transform.position = Vector3.Lerp(from, to, a);
                cam.transform.rotation = Quaternion.LookRotation(Vector3.Lerp(spot, look + Vector3.up * 12, a) - cam.transform.position);
                Hud.I.fade = Mathf.Clamp01(1 - t * 0.7f);
                Hud.I.loading = ready ? null : "Streaming Budapest… " + (tiles && !tilesFailed ? tiles.ComputeLoadProgress().ToString("0") + "%" : "fallback");
                if (t > 15f && !tilesFailed && tiles && tiles.ComputeLoadProgress() < 1f) yield return GoFallback();
                yield return null;
            }
            Hud.I.loading = null;
            if (!roads.Nearest(spot, out var rp, out var dir)) { rp = spot; dir = Vector3.forward; }
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
            floorY = rp.y; MakeFloor(rp);
            hero = Hero.Create(rp + side * 6f + Vector3.up * 1.2f);
            hero.transform.rotation = Quaternion.LookRotation(-side);
            bravura = CarFactory.Make(rp + dir * 10f + side * 1.8f + Vector3.up * 1f, Quaternion.LookRotation(dir), "Bravura", new Color(0.35f, 0.42f, 0.22f));
            bravura.aiDriven = true;
            Props.Venue(rp + side * 14f, -side, rp.y);
            Props.Billboard(rp + side * 16f + dir * 22f, -side, rp.y);
            yield return new WaitForSeconds(0.5f);
            cam.cinematic = false; cam.target = hero.transform; cam.SnapBehind(); cam.yaw += 25;
            introDone = true; Hud.I.Area("Óbuda"); Hud.I.Subtitle(puzl.joke, 4f);
        }

        IEnumerator Spawner()
        {
            while (true)
            {
                yield return new WaitForSeconds(1f);
                if (!hero || busy || !roads) continue;
                Vector3 me = hero.car ? hero.car.transform.position : hero.transform.position;
                int cops = 0, traffic = 0;
                foreach (var c in FindObjectsByType<ArcadeCar>(FindObjectsSortMode.None))
                {
                    if (c.playerDriven || c == bravura) continue;
                    float d = Vector3.Distance(c.transform.position, me);
                    if (d > 350f) { Destroy(c.gameObject); continue; }
                    if (c.isPolice) cops++; else traffic++;
                }
                if (cops < Mathf.Min(Wanted, 4)) SpawnCar(me, true);
                if (traffic < 5) SpawnCar(me, false);
                if (FindObjectsByType<Ped>(FindObjectsSortMode.None).Length < 10 && roads.Nearest(me + Random.insideUnitSphere.normalized * 40f, out var pp, out var pd))
                    Ped.Create(pp + Vector3.Cross(Vector3.up, pd) * 6.5f * (Random.value > 0.5f ? 1 : -1) + Vector3.up, Random.value < 0.1f);
            }
        }
        void SpawnCar(Vector3 me, bool police)
        {
            Vector2 r = Random.insideUnitCircle.normalized * Random.Range(90f, 140f);
            if (!roads.Nearest(me + new Vector3(r.x, 0, r.y), out var p, out var dir)) return;
            if (Vector3.Distance(p, me) < 60f) return;
            var car = CarFactory.Make(p + Vector3.up * 1.2f, Quaternion.LookRotation(dir), police ? "Rendőrség" : "Taxi",
                police ? new Color(0.1f, 0.15f, 0.4f) : (Random.value < 0.5f ? new Color(0.95f, 0.8f, 0.1f) : Color.HSVToRGB(Random.value, 0.4f, 0.6f)), police);
            car.gameObject.AddComponent<CarAI>();
        }

        GameObject floor; float floorY, floorT;
        void MakeFloor(Vector3 at)
        {
            floor = new GameObject("SafetyFloor"); floor.layer = Layers.Roads;
            var bc = floor.AddComponent<BoxCollider>(); bc.size = new Vector3(600f, 1f, 600f);
            floor.transform.position = new Vector3(at.x, at.y - 0.9f, at.z);
        }
        void KeepFloor()
        {
            if (!hero || !floor) return;
            Transform t = hero.car ? hero.car.transform : hero.transform;
            Vector3 me = t.position;
            if ((floorT -= Time.deltaTime) < 0) { floorT = 0.5f; if (roads && roads.Nearest(me, out var rp, out _) && Vector3.Distance(new Vector3(rp.x, 0, rp.z), new Vector3(me.x, 0, me.z)) < 60f) floorY = rp.y; }
            floor.transform.position = new Vector3(me.x, floorY - 0.9f, me.z);
            if (me.y < floorY - 25f || float.IsNaN(me.y) || float.IsInfinity(me.y))
            {
                Vector3 p = new Vector3(float.IsNaN(me.x) ? 0 : me.x, floorY + 2f, float.IsNaN(me.z) ? 0 : me.z);
                if (hero.car) hero.car.Place(p, Quaternion.LookRotation(Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized + Vector3.forward * 0.001f));
                else { hero.cc.enabled = false; hero.transform.position = p; hero.cc.enabled = true; }
            }
            if (bravura && !bravura.playerDriven && bravura.transform.position.y < floorY - 25f) bravura.Place(new Vector3(bravura.transform.position.x, floorY + 2f, bravura.transform.position.z), Quaternion.identity);
        }

        void Update()
        {
            KeepFloor();
            if (In.Pause && introDone) { paused = !paused; Time.timeScale = paused ? 0 : 1; In.Blocked = paused; AudioListener.pause = paused; if (Hud.I) Hud.I.paused = paused; }
            if (!introDone || paused) return;
            if (!autoStarted && (In.DownRaw(Key.F11) || PlayerPrefs.GetInt("GN_AutoDemo", 0) == 1)) { autoStarted = true; PlayerPrefs.SetInt("GN_AutoDemo", 0); StartCoroutine(AutoPilot()); }
            for (int i = 0; i < 6; i++) if (In.DownRaw(Key.F1 + i) && !busy) StartCoroutine(FastTravel(i));
            if (In.DownRaw(Key.F9) && roads) roads.SetVisible(!roads.visibleRoads);
            if (In.DownRaw(Key.F7) && tiles) { Fidelity.Current = (FidelityPreset)(((int)Fidelity.Current + 1) % 3); Fidelity.Apply(tiles, Fidelity.Current); Hud.I.Subtitle("Fidelity: " + Fidelity.Current, 2f); }
            if (hero && !hero.car && In.Reset) Rescue();
            heatFlash -= Time.deltaTime;
            if (heat > 0 && Time.time - lastHeatTime > 14f) heat = Mathf.Max(0, heat - Time.deltaTime * 0.25f);
            if (sugarRush > 0) sugarRush -= Time.deltaTime;
            if (colorAdj != null) { colorAdj.saturation.value = sugarRush > 0 ? 45f : -6f; colorAdj.hueShift.value = sugarRush > 0 ? Mathf.Sin(Time.time * 2f) * 25f : 0f; }
            if (Radio.I) Radio.I.pitchMul = sugarRush > 0 ? 1.15f : 1f;
            if (hero && hero.car && hero.car.nitro) cam.Shake(0.15f);
        }

        public IEnumerator FastTravel(int i)
        {
            busy = true; var p = Geo.Places[i]; Vector3 spot = Geo.Flat(p.lat, p.lon), look = Geo.Flat(p.lookLat, p.lookLon);
            for (float f = 0; f < 1; f += Time.deltaTime * 3) { Hud.I.fade = f; yield return null; }
            Hud.I.fade = 1; cam.cinematic = true; cam.transform.position = spot + Vector3.up * 80f; cam.transform.rotation = Quaternion.LookRotation(look - cam.transform.position);
            Hud.I.loading = "Fast travel: " + p.name;
            bool ready = false; StartCoroutine(Wrap(roads.PrepareArea(spot, 220), () => ready = true));
            float t = 0; while (!ready && t < 20f) { t += Time.deltaTime; yield return null; }
            if (roads.Nearest(spot, out var rp, out var dir))
            {
                if (Vector3.Dot(dir, look - rp) < 0) dir = -dir;
                if (hero.car) hero.car.Place(rp + Vector3.up * 1.2f, Quaternion.LookRotation(dir));
                else { hero.cc.enabled = false; hero.transform.position = rp + Vector3.up * 1.2f; hero.transform.rotation = Quaternion.LookRotation(dir); hero.cc.enabled = true; }
            }
            Hud.I.loading = null; cam.cinematic = false; cam.SnapBehind();
            Vector3 lv = look - cam.target.position; cam.yaw = Quaternion.LookRotation(new Vector3(lv.x, 0, lv.z)).eulerAngles.y;
            for (float f = 1; f > 0; f -= Time.deltaTime * 2) { Hud.I.fade = f; yield return null; }
            Hud.I.fade = 0; Hud.I.Area(p.name); Hud.I.Subtitle(p.joke, 4f); busy = false;
        }
    }
}
