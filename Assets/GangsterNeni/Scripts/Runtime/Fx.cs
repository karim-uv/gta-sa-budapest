using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GangsterNeni
{
    public static class Fx
    {
        public static ParticleSystem Particles(Transform parent, Vector3 localPos, Color c, float rate, float size, float speed, float life, bool additive = false, string name = "FX")
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.startColor = c; main.startSize = size; main.startSpeed = speed; main.startLifetime = life; main.maxParticles = 2000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.2f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient(); grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = grad;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mat.ParticleMat(c, additive);
            ps.Play();
            return ps;
        }

        public static void Burst(Vector3 pos, Color c, int count, float size, float speed, float life, bool additive = false)
        {
            var ps = Particles(null, pos, c, 0, size, speed, life, additive, "Burst");
            ps.transform.position = pos;
            var main = ps.main; main.loop = false; main.gravityModifier = 0.5f;
            ps.Emit(count);
            Object.Destroy(ps.gameObject, life + 0.5f);
        }

        public static void Explosion(Vector3 pos, Color c)
        {
            Burst(pos, c, 120, 2.2f, 12f, 1.4f, true);
            Burst(pos, new Color(0.2f, 0.2f, 0.2f, 0.8f), 60, 3f, 5f, 3f);
            var l = new GameObject("ExplosionLight").AddComponent<Light>(); l.transform.position = pos + Vector3.up * 2; l.type = LightType.Point; l.range = 30; l.intensity = 30; l.color = c;
            Object.Destroy(l.gameObject, 0.4f);
            Sfx.Play(Sfx.Boom, pos, 1f);
            foreach (var col in Physics.OverlapSphere(pos, 8f))
            {
                if (col.attachedRigidbody) col.attachedRigidbody.AddExplosionForce(9000f, pos, 8f, 1f, ForceMode.Impulse);
                var ped = col.GetComponentInParent<Ped>(); if (ped) ped.Knock((col.transform.position - pos).normalized * 10f);
            }
        }

        public static ParticleSystem Snow(Transform cam)
        {
            var ps = Particles(cam, new Vector3(0, 12, 10), new Color(1, 1, 1, 0.9f), 900, 0.09f, 0f, 7f, false, "Snow");
            var main = ps.main; main.gravityModifier = 0.06f; main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(70, 1, 70);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.6f, 0.9f); vel.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f); vel.y = new ParticleSystem.MinMaxCurve(-1.6f, -1.0f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.4f; noise.frequency = 0.3f;
            return ps;
        }

        public static Volume Post()
        {
            var go = new GameObject("PostFX"); var v = go.AddComponent<Volume>(); v.isGlobal = true; v.priority = 1;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = p.Add<Bloom>(true); bloom.intensity.Override(0.7f); bloom.threshold.Override(1.0f); bloom.scatter.Override(0.65f);
            var vig = p.Add<Vignette>(true); vig.intensity.Override(0.28f); vig.smoothness.Override(0.45f);
            var ca = p.Add<ColorAdjustments>(true); ca.contrast.Override(14f); ca.saturation.Override(-6f); ca.postExposure.Override(0.1f);
            var wb = p.Add<WhiteBalance>(true); wb.temperature.Override(-8f); wb.tint.Override(2f);
            var smh = p.Add<ShadowsMidtonesHighlights>(true);
            smh.shadows.Override(new Vector4(0.92f, 1.02f, 0.95f, -0.04f)); smh.highlights.Override(new Vector4(1.08f, 1.0f, 0.88f, 0.02f));
            var tm = p.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            v.sharedProfile = p;
            return v;
        }

        public static ColorAdjustments ColorAdj(Volume v) { v.sharedProfile.TryGet(out ColorAdjustments ca); return ca; }
    }
}
