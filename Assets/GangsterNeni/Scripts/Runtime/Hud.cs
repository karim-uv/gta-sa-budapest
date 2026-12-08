using UnityEngine;

namespace GangsterNeni
{
    // SA-style HUD drawn with IMGUI + free display fonts (Bangers / Anton, OFL).
    public class Hud : MonoBehaviour
    {
        public static Hud I;
        Font big, body; Texture2D paprika, white, circle;
        string sub; float subT; string radio; float radioT; string bigText, bigSub; float bigT; Color bigCol;
        string area; float areaT; public string objective; public float fade; public bool showHelp = true; public string loading;
        public bool paused;

        void Awake()
        {
            I = this;
            big = Resources.Load<Font>("Fonts/Bangers-Regular"); body = Resources.Load<Font>("Fonts/Anton-Regular");
            paprika = Tex.Paprika(); white = Texture2D.whiteTexture; circle = Tex.Circle();
        }
        public void Subtitle(string s, float t) { sub = s; subT = t; }
        public void ShowRadio(string s) { radio = s; radioT = 2.5f; }
        public void Big(string s, string subLine, float t, Color c) { bigText = s; bigSub = subLine; bigT = t; bigCol = c; }
        public void Area(string s) { area = s; areaT = 4f; }

        void Update() { subT -= Time.unscaledDeltaTime; radioT -= Time.unscaledDeltaTime; bigT -= Time.unscaledDeltaTime; areaT -= Time.unscaledDeltaTime; if (In.DownRaw(UnityEngine.InputSystem.Key.F10)) showHelp = !showHelp; }

        GUIStyle S(Font f, int size, Color c, TextAnchor a = TextAnchor.UpperLeft)
        {
            var s = new GUIStyle(GUI.skin.label) { font = f, fontSize = Mathf.RoundToInt(size * Screen.height / 1080f), alignment = a, wordWrap = true };
            s.normal.textColor = c; return s;
        }
        void Outlined(Rect r, string t, GUIStyle s, float o = 2f)
        {
            var c = s.normal.textColor; s.normal.textColor = Color.black;
            for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) if (x != 0 || y != 0) GUI.Label(new Rect(r.x + x * o, r.y + y * o, r.width, r.height), t, s);
            s.normal.textColor = c; GUI.Label(r, t, s);
        }

        void OnGUI()
        {
            float W = Screen.width, H = Screen.height, k = H / 1080f;
            var g = Game.I;
            if (g && !g.introDone) { DrawFade(); DrawBig(W, H, k); return; }
            if (g)
            {
                // top-right: clock, health/armor bars, money, wanted
                var clock = S(body, 44, new Color(0.9f, 0.9f, 0.9f), TextAnchor.UpperRight);
                Outlined(new Rect(W - 420 * k, 20 * k, 390 * k, 60 * k), System.DateTime.Now.ToString("HH:mm"), clock);
                Bar(new Rect(W - 330 * k, 82 * k, 300 * k, 18 * k), Hero.I ? Hero.I.health / 100f : 1, new Color(0.7f, 0.1f, 0.1f));
                Bar(new Rect(W - 330 * k, 106 * k, 300 * k, 12 * k), g.nitro, new Color(0.2f, 0.6f, 1f));
                var money = S(body, 52, new Color(0.25f, 0.55f, 0.2f), TextAnchor.UpperRight);
                Outlined(new Rect(W - 520 * k, 120 * k, 490 * k, 70 * k), "$" + g.money.ToString("00000000"), money);
                for (int i = 0; i < 5; i++)
                {
                    GUI.color = i < g.Wanted ? Color.white : new Color(0.15f, 0.15f, 0.15f, 0.55f);
                    if (i < g.Wanted && g.heatFlash > 0 && Mathf.Repeat(Time.time * 6, 1) > 0.5f) GUI.color = new Color(1, 1, 1, 0.3f);
                    GUI.DrawTexture(new Rect(W - (80 + i * 58) * k, 195 * k, 50 * k, 50 * k), paprika);
                }
                GUI.color = Color.white;
                // weapon / sugar rush
                if (Hero.I) Outlined(new Rect(W - 520 * k, 250 * k, 490 * k, 40 * k), Hero.Weapons[Hero.I.weapon], S(body, 28, Color.white, TextAnchor.UpperRight));
                if (g.sugarRush > 0) Outlined(new Rect(W - 520 * k, 290 * k, 490 * k, 50 * k), "SUGAR RUSH " + g.sugarRush.ToString("0"), S(big, 40, new Color(1f, 0.6f, 0.9f), TextAnchor.UpperRight));
                DrawRadar(new Rect(40 * k, H - 300 * k, 260 * k, 260 * k));
                if (Hero.I && Hero.I.car) Outlined(new Rect(320 * k, H - 90 * k, 400 * k, 60 * k), Mathf.RoundToInt(Hero.I.car.Speed * 3.6f) + " km/h  " + Hero.I.car.modelName, S(body, 34, Color.white));
            }
            if (!string.IsNullOrEmpty(objective)) Outlined(new Rect(W * 0.2f, H - 210 * k, W * 0.6f, 50 * k), objective, S(body, 30, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter));
            if (subT > 0) Outlined(new Rect(W * 0.15f, H - 160 * k, W * 0.7f, 90 * k), sub, S(body, 34, Color.white, TextAnchor.UpperCenter));
            if (radioT > 0) Outlined(new Rect(0, 30 * k, W, 70 * k), radio, S(big, 56, new Color(0.95f, 0.75f, 0.2f), TextAnchor.UpperCenter));
            if (areaT > 0) Outlined(new Rect(0, H - 420 * k, W - 60 * k, 100 * k), area, S(big, 72, new Color(0.85f, 0.9f, 1f), TextAnchor.LowerRight), 3);
            if (!string.IsNullOrEmpty(loading)) Outlined(new Rect(40 * k, 30 * k, 900 * k, 40 * k), loading, S(body, 26, Color.white));
            if (showHelp) GUI.Label(new Rect(40 * k, 70 * k, 900 * k, 200 * k), "WASD drive/walk · Mouse look · F enter/exit · LMB fire · Tab weapon · Shift nitro/sprint · Space handbrake/jump\nQ radio · E interact · R rescue · F1–F6 fast travel · F9 roads · F10 help · Esc pause", S(body, 20, new Color(1, 1, 1, 0.75f)));
            if (paused) DrawPause(W, H, k);
            DrawBig(W, H, k); DrawFade();
        }
        void DrawBig(float W, float H, float k)
        {
            if (bigT <= 0) return;
            Outlined(new Rect(0, H * 0.32f, W, 150 * k), bigText, S(big, 120, bigCol, TextAnchor.MiddleCenter), 4);
            if (!string.IsNullOrEmpty(bigSub)) Outlined(new Rect(0, H * 0.32f + 140 * k, W, 70 * k), bigSub, S(body, 44, Color.white, TextAnchor.MiddleCenter));
        }
        void DrawFade() { if (fade <= 0) return; GUI.color = new Color(0, 0, 0, fade); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), white); GUI.color = Color.white; }
        void Bar(Rect r, float v, Color c)
        {
            GUI.color = Color.black; GUI.DrawTexture(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), white);
            GUI.color = c * 0.4f; GUI.DrawTexture(r, white); GUI.color = c; GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(v), r.height), white); GUI.color = Color.white;
        }
        void DrawRadar(Rect r)
        {
            GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(r, circle); GUI.color = Color.white;
            if (!Hero.I) return; Transform me = Hero.I.car ? Hero.I.car.transform : Hero.I.transform;
            float yaw = CamRig.I ? CamRig.I.transform.eulerAngles.y : me.eulerAngles.y; Vector2 c = r.center; float scale = r.width / 2 / 250f;
            void Blip(Vector3 wp, Color col, float sz)
            {
                Vector3 d = wp - me.position; Vector2 v = new Vector2(d.x, d.z); v = Rot(v, yaw) * scale;
                if (v.magnitude > r.width / 2 - 6) v = v.normalized * (r.width / 2 - 6);
                GUI.color = col; GUI.DrawTexture(new Rect(c.x + v.x - sz / 2, c.y - v.y - sz / 2, sz, sz), circle);
            }
            if (Game.I && Game.I.objectivePos.HasValue) Blip(Game.I.objectivePos.Value, Color.yellow, 16);
            foreach (var car in FindObjectsByType<ArcadeCar>(FindObjectsSortMode.None)) if (car.isPolice) Blip(car.transform.position, Color.blue, 9);
            Blip(me.position, Color.white, 12); GUI.color = Color.white;
            GUI.Label(new Rect(c.x - 10, r.y - 4, 20, 20), "N", S(body, 18, Color.white, TextAnchor.UpperCenter));
        }
        static Vector2 Rot(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad; return new Vector2(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a)); }
        void DrawPause(float W, float H, float k)
        {
            GUI.color = new Color(0, 0, 0, 0.7f); GUI.DrawTexture(new Rect(0, 0, W, H), white); GUI.color = Color.white;
            Outlined(new Rect(0, 120 * k, W, 120 * k), "GANGSTER NÉNI: BUDAPEST", S(big, 90, new Color(0.95f, 0.75f, 0.2f), TextAnchor.MiddleCenter), 3);
            float y = 300 * k;
            foreach (var p in Geo.Places) { GUI.Label(new Rect(W * 0.35f, y, W * 0.5f, 40 * k), p.key + "  " + p.name, S(body, 32, Color.white)); y += 46 * k; }
            GUI.Label(new Rect(W * 0.35f, y + 20 * k, W * 0.5f, 40 * k), "F7 fidelity: " + Fidelity.Current + "    F9 visible roads    Esc resume", S(body, 26, new Color(1, 1, 1, 0.8f)));
        }
    }
}
