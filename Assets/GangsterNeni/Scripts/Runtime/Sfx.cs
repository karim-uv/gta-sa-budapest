using UnityEngine;

namespace GangsterNeni
{
    // Procedurally generated one-shots (no ripped audio). All original.
    public static class Sfx
    {
        const int SR = 22050;
        static AudioClip click, blip, boom, passed, horn, thud, throwS, siren, engine, wasted, crunch, choir;
        static AudioClip Make(string name, float secs, System.Func<float, float> f)
        {
            int n = (int)(secs * SR); var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)SR), -1, 1);
            var c = AudioClip.Create(name, n, 1, SR, false); c.SetData(d, 0); return c;
        }
        static float Sq(float t, float f) => Mathf.Sign(Mathf.Sin(2 * Mathf.PI * f * t));
        static float Sin(float t, float f) => Mathf.Sin(2 * Mathf.PI * f * t);
        static float Noise() => Random.value * 2 - 1;
        static float Env(float t, float a, float d) => t < a ? t / a : Mathf.Exp(-(t - a) / d);

        public static AudioClip Click => click ? click : (click = Make("click", 0.35f, t => (t < 0.02f ? Noise() * 0.8f : 0) + Noise() * 0.15f * Env(t, 0.01f, 0.08f) + Sq(t, 1200) * 0.2f * Env(t, 0.001f, 0.02f)));
        public static AudioClip Blip => blip ? blip : (blip = Make("blip", 0.25f, t => Sq(t, t < 0.1f ? 880 : 1320) * 0.25f * Env(t, 0.005f, 0.1f)));
        public static AudioClip Boom => boom ? boom : (boom = Make("boom", 1.6f, t => (Noise() * 0.8f + Sin(t, 50 - t * 20) * 0.6f) * Env(t, 0.005f, 0.35f)));
        public static AudioClip Thud => thud ? thud : (thud = Make("thud", 0.25f, t => (Noise() * 0.5f + Sin(t, 90)) * Env(t, 0.002f, 0.05f)));
        public static AudioClip Throw => throwS ? throwS : (throwS = Make("throw", 0.2f, t => Noise() * 0.3f * Env(t, 0.03f, 0.05f)));
        public static AudioClip Horn => horn ? horn : (horn = Make("horn", 0.5f, t => (Sq(t, 392) * 0.5f + Sq(t, 494) * 0.5f) * 0.25f * Env(t, 0.01f, 1f)));
        public static AudioClip Crunch => crunch ? crunch : (crunch = Make("crunch", 0.5f, t => Noise() * 0.6f * Env(t, 0.002f, 0.12f) * (0.5f + 0.5f * Sq(t, 30))));
        public static AudioClip Engine => engine ? engine : (engine = Make("engine", 1f, t => (Sq(t, 55) * 0.3f + Sin(t, 110) * 0.3f + Noise() * 0.08f) * 0.5f));
        public static AudioClip Siren => siren ? siren : (siren = Make("siren", 2f, t => Sin(t, 700 + 350 * Mathf.Sin(2 * Mathf.PI * t * 1f)) * 0.25f));
        public static AudioClip Choir => choir ? choir : (choir = Make("choir", 4f, t => (Sin(t, 261.6f) + Sin(t, 329.6f) * 0.8f + Sin(t, 392f) * 0.7f + Sin(t, 523.2f) * 0.4f) * 0.12f * (1 + 0.1f * Sin(t, 5)) * Mathf.Min(1, t * 2) * Mathf.Min(1, (4 - t) * 2)));
        // Original "mission passed" fanfare: rising arpeggio then held chord.
        public static AudioClip Passed => passed ? passed : (passed = Make("passed", 3.2f, t =>
        {
            float[] notes = { 392, 523.25f, 659.25f, 783.99f };
            int i = Mathf.Min(3, (int)(t / 0.18f)); float f = notes[i];
            float v = t < 0.72f ? Sq(t, f) * 0.3f * Env(t % 0.18f, 0.005f, 0.15f) : (Sq(t, 523.25f) + Sq(t, 659.25f) + Sq(t, 783.99f)) * 0.12f * Env(t - 0.72f, 0.02f, 1.2f);
            return v + Sin(t, 65.4f) * 0.3f * Env(t, 0.01f, 1.5f);
        }));
        public static AudioClip Wasted => wasted ? wasted : (wasted = Make("wasted", 2.5f, t => (Sin(t, 220 - t * 60) * 0.4f + Noise() * 0.05f) * Env(t, 0.01f, 1.2f)));

        public static void Play(AudioClip c, Vector3 pos, float vol = 1f)
        {
            var go = new GameObject("sfx"); go.transform.position = pos;
            var a = go.AddComponent<AudioSource>(); a.clip = c; a.volume = vol; a.spatialBlend = 0.7f; a.minDistance = 8; a.Play();
            Object.Destroy(go, c.length + 0.1f);
        }
        public static void Play2D(AudioClip c, float vol = 1f, float pitch = 1f)
        {
            var go = new GameObject("sfx2d"); var a = go.AddComponent<AudioSource>(); a.clip = c; a.volume = vol; a.pitch = pitch; a.spatialBlend = 0; a.ignoreListenerPause = true; a.Play();
            Object.Destroy(go, c.length / pitch + 0.1f);
        }
    }
}
