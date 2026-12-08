using UnityEngine;

namespace GangsterNeni
{
    // Synthesised Hungarian stations (original, procedurally generated). Q cycles.
    public class Radio : MonoBehaviour
    {
        public static Radio I;
        public static readonly string[] Stations = { "Rádió Pogácsa", "Mulatós Drift FM", "Localhost 127.0", "Radio Off" };
        public static readonly string[] Jingles = {
            "♪ Rádió Pogácsa — warm, flaky, and slightly too salty. ♪",
            "♪ Mulatós Drift FM — sideways since 1998! ♪",
            "♪ Localhost 127.0 — there's no place like home. ♪", "" };
        public int station = 0;
        AudioSource src; AudioClip[] clips;
        public float pitchMul = 1f;
        const int SR = 22050;

        void Awake()
        {
            I = this;
            src = gameObject.AddComponent<AudioSource>(); src.loop = true; src.spatialBlend = 0; src.volume = 0.35f;
            clips = new[] { Polka(), Mulatos(), LoFi() };
        }

        public void SetOn(bool on)
        {
            if (on && station < clips.Length) { if (!src.isPlaying) { src.clip = clips[station]; src.Play(); } }
            else src.Stop();
        }

        public void Next()
        {
            station = (station + 1) % Stations.Length;
            Sfx.Play2D(Sfx.Click, 0.6f);
            if (station < clips.Length) { src.clip = clips[station]; src.time = Random.Range(0f, 10f); src.Play(); } else src.Stop();
            if (Hud.I) { Hud.I.ShowRadio(Stations[station]); if (Jingles[station] != "") Hud.I.Subtitle(Jingles[station], 3f); }
        }

        void Update() { src.pitch = pitchMul; }

        static float Sin(float t, float f) => Mathf.Sin(2 * Mathf.PI * f * t);
        static float Sq(float t, float f) => Mathf.Sin(2 * Mathf.PI * f * t) > 0 ? 1 : -1;
        static float Saw(float t, float f) => 2 * ((t * f) % 1f) - 1;
        static float Env(float t, float d) => Mathf.Exp(-t / d);
        static float N(int semi) => 440f * Mathf.Pow(2, semi / 12f);

        static AudioClip Build(string name, float secs, System.Func<float, float> f)
        {
            int n = (int)(secs * SR); var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)SR) * 0.6f, -1, 1);
            var c = AudioClip.Create(name, n, 1, SR, false); c.SetData(d, 0); return c;
        }

        // Oom-pah polka in C, 2/4 at 120 bpm.
        static AudioClip Polka()
        {
            int[] mel = { 7, 7, 9, 7, 12, 11, 9, 7, 5, 5, 7, 5, 9, 7, 5, 4, 7, 7, 9, 7, 12, 14, 16, 12, 11, 9, 7, 11, 12, 12, 12, -99 };
            int[] bass = { -21, -14, -21, -14, -19, -12, -19, -12 };
            float beat = 0.25f;
            return Build("polka", mel.Length * beat, t =>
            {
                int i = (int)(t / beat); float lt = t % beat;
                float m = mel[i] == -99 ? 0 : Sq(t, N(mel[i] - 9)) * 0.18f * Env(lt, 0.15f) + Sin(t, N(mel[i] + 3)) * 0.1f * Env(lt, 0.2f);
                int b = i % 8; float bs = Sin(t, N(bass[b] - 9)) * 0.45f * Env(lt, 0.12f);
                float chord = (i % 2 == 1) ? (Sq(t, N(-5)) + Sq(t, N(-2))) * 0.06f * Env(lt, 0.06f) : 0;
                return m + bs + chord;
            });
        }

        // Fast mulatós: four-on-the-floor + minor synth arpeggio.
        static AudioClip Mulatos()
        {
            float beat = 60f / 140f;
            int[] arp = { 0, 3, 7, 12, 7, 3, 0, 3, -2, 2, 5, 10, 5, 2, -2, 2 };
            return Build("mulatos", beat * 32, t =>
            {
                float bt = t % beat; int step = (int)(t / (beat / 2)) % arp.Length; float st = t % (beat / 2);
                float kick = Sin(t, 50 + 120 * Env(bt, 0.03f)) * Env(bt, 0.15f) * 0.6f;
                float hat = (Random.value * 2 - 1) * Env((t + beat / 2) % beat, 0.02f) * 0.15f;
                float syn = Saw(t, N(arp[step] - 9)) * 0.14f * Env(st, 0.18f) + Saw(t, N(arp[step] + 3) * 1.005f) * 0.06f * Env(st, 0.18f);
                int bar = (int)(t / (beat * 4)) % 2; float bass = Sq(t, N((bar == 0 ? -21 : -23))) * 0.15f * (bt < beat * 0.5f ? 1 : 0.4f);
                return kick + hat + syn + bass;
            });
        }

        // Lo-fi chords with vinyl crackle.
        static AudioClip LoFi()
        {
            int[][] chords = { new[] { 0, 4, 7, 11 }, new[] { -3, 0, 4, 7 }, new[] { 2, 5, 9, 12 }, new[] { -5, -1, 2, 5 } };
            float bar = 2.4f;
            return Build("lofi", bar * 8, t =>
            {
                var ch = chords[(int)(t / bar) % 4]; float bt = t % bar;
                float s = 0; foreach (var n in ch) s += Sin(t, N(n - 12)) * 0.08f * (0.6f + 0.4f * Env(bt, 1.2f));
                float beat = bar / 4; float b = t % beat; int bi = (int)(t / beat) % 4;
                float kick = (bi == 0 || bi == 2) ? Sin(t, 55 + 60 * Env(b, 0.02f)) * Env(b, 0.12f) * 0.4f : 0;
                float snare = (bi == 1 || bi == 3) ? (Random.value * 2 - 1) * Env(b, 0.06f) * 0.15f : 0;
                float crackle = Random.value > 0.9993f ? (Random.value - 0.5f) * 0.8f : (Random.value - 0.5f) * 0.01f;
                return s + kick + snare + crackle;
            });
        }
    }
}
