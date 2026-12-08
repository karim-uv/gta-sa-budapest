using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GangsterNeni
{
    public static class Layers
    {
        public static int Tiles => L("Tiles", 8);
        public static int Roads => L("Roads", 9);
        public static int Walls => L("Walls", 10);
        public static int Vehicle => L("Vehicle", 11);
        public static int Player => L("Player", 12);
        public static int Ped => L("Ped", 13);
        static int L(string n, int fb) { int l = LayerMask.NameToLayer(n); return l < 0 ? fb : l; }
        public static int DriveMask => (1 << Roads) | (1 << Walls) | (1 << 0) | (1 << Vehicle);
        public static int GroundMask => (1 << Roads) | (1 << Tiles) | (1 << 0);
        public static void SetupCollisionMatrix()
        {
            Physics.IgnoreLayerCollision(Vehicle, Tiles, true);
            Physics.IgnoreLayerCollision(Ped, Tiles, true);
        }
        public static void SetRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetRecursive(t.gameObject, layer);
        }
    }

    public static class Mat
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static Shader lit, unlit, particle;
        public static Shader Lit => lit ? lit : (lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        public static Shader Unlit => unlit ? unlit : (unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"));
        public static Shader Particle => particle ? particle : (particle = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Unlit);

        public static Material Color(Color c, float smooth = 0.3f, float metal = 0f)
        {
            string key = "c" + c + smooth + metal;
            if (cache.TryGetValue(key, out var m) && m) return m;
            m = new Material(Lit);
            m.SetColor("_BaseColor", c); m.color = c;
            m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            cache[key] = m; return m;
        }
        public static Material Emissive(Color c, float intensity = 2f)
        {
            string key = "e" + c + intensity;
            if (cache.TryGetValue(key, out var m) && m) return m;
            m = new Material(Lit);
            m.SetColor("_BaseColor", c * 0.5f);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", c * intensity);
            cache[key] = m; return m;
        }
        public static Material UnlitTex(Texture tex, Color tint)
        {
            var m = new Material(Unlit);
            m.SetTexture("_BaseMap", tex); m.mainTexture = tex; m.SetColor("_BaseColor", tint);
            return m;
        }
        public static Material ParticleMat(Color c, bool additive = false)
        {
            var m = new Material(Particle);
            m.SetColor("_BaseColor", c);
            var tex = Tex.SoftDot();
            m.SetTexture("_BaseMap", tex); m.mainTexture = tex;
            // transparent surface
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", additive ? (int)UnityEngine.Rendering.BlendMode.One : (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            return m;
        }
    }

    public static class Tex
    {
        static Texture2D softDot, paprika, circle;
        public static Texture2D SoftDot()
        {
            if (softDot) return softDot;
            int s = 32; softDot = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(s / 2f - .5f, s / 2f - .5f)) / (s / 2f);
                softDot.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - d) * Mathf.Clamp01(1 - d)));
            }
            softDot.Apply(); return softDot;
        }
        public static Texture2D Circle()
        {
            if (circle) return circle;
            int s = 128; circle = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(s / 2f - .5f, s / 2f - .5f));
                circle.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(s / 2f - d)));
            }
            circle.Apply(); return circle;
        }
        // A red paprika (chili) icon used instead of GTA stars.
        public static Texture2D Paprika()
        {
            if (paprika) return paprika;
            int s = 64; paprika = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) paprika.SetPixel(x, y, clear);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float u = x / (float)s, v = y / (float)s;
                // curved body: centre line bends, width tapers toward the tip (bottom)
                float cx = 0.5f + 0.18f * Mathf.Sin((1 - v) * 2.2f) - 0.1f;
                float w = Mathf.Lerp(0.02f, 0.2f, Mathf.SmoothStep(0, 1, (v - 0.05f) / 0.65f));
                if (v > 0.05f && v < 0.78f && Mathf.Abs(u - cx) < w)
                {
                    float shade = 1 - Mathf.Abs(u - cx) / w * 0.5f;
                    paprika.SetPixel(x, y, new Color(0.85f * shade + 0.1f, 0.05f, 0.03f, 1));
                }
                if (Mathf.Abs(u - cx) < 0.04f && v >= 0.78f && v < 0.95f) paprika.SetPixel(x, y, new Color(0.1f, 0.55f, 0.1f, 1));
                if (Mathf.Abs(u - cx) < 0.15f && v >= 0.74f && v < 0.8f) paprika.SetPixel(x, y, new Color(0.15f, 0.6f, 0.12f, 1));
            }
            // black outline
            var src = paprika.GetPixels(); var dst = (Color[])src.Clone();
            for (int y = 1; y < s - 1; y++) for (int x = 1; x < s - 1; x++)
                if (src[y * s + x].a < 0.5f && (src[y * s + x + 1].a > .5f || src[y * s + x - 1].a > .5f || src[(y + 1) * s + x].a > .5f || src[(y - 1) * s + x].a > .5f))
                    dst[y * s + x] = Color.black;
            paprika.SetPixels(dst); paprika.Apply(); return paprika;
        }
    }

    public static class Prim
    {
        public static GameObject Box(Transform parent, Vector3 pos, Vector3 size, Material m, bool collider = false, string name = "Box")
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name;
            if (!collider) Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m; return g;
        }
        public static GameObject Shape(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default, string name = null)
        {
            var g = GameObject.CreatePrimitive(t); if (name != null) g.name = name;
            Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = euler;
            g.GetComponent<Renderer>().sharedMaterial = m; return g;
        }
    }

    // Keyboard / mouse / gamepad polling wrapper (new Input System).
    public static class In
    {
        static Keyboard K => Keyboard.current;
        static Mouse M => Mouse.current;
        static Gamepad G => Gamepad.current;
        public static bool Blocked;
        static bool LegacyMouseDown(int b) { try { return Input.GetMouseButtonDown(b); } catch { return false; } }
        public static bool AutoOn, AutoNitro, AutoInteract; public static float AutoThrottle, AutoSteer;
        static readonly Dictionary<Key, KeyCode> map = new Dictionary<Key, KeyCode>();
        static KeyCode KC(Key k)
        {
            if (map.TryGetValue(k, out var c)) return c;
            string n = k.ToString();
            if (k == UnityEngine.InputSystem.Key.Enter) n = "Return";
            else if (n.StartsWith("Digit")) n = "Alpha" + n.Substring(5);
            else if (n.EndsWith("Arrow")) n = n.Substring(0, n.Length - 5) + "Arrow";
            if (!System.Enum.TryParse(n, out c)) c = KeyCode.None;
            map[k] = c; return c;
        }
        static bool LegacyKey(Key k) { try { var c = KC(k); return c != KeyCode.None && Input.GetKey(c); } catch { return false; } }
        static bool LegacyDown(Key k) { try { var c = KC(k); return c != KeyCode.None && Input.GetKeyDown(c); } catch { return false; } }
        static bool Raw(Key k) => (K != null && K[k].isPressed) || LegacyKey(k);
        public static bool Key(Key k) => !Blocked && Raw(k);
        public static bool Down(Key k) => !Blocked && ((K != null && K[k].wasPressedThisFrame) || LegacyDown(k));
        public static bool DownRaw(Key k) => (K != null && K[k].wasPressedThisFrame) || LegacyDown(k);
        public static Vector2 Move
        {
            get
            {
                if (Blocked) return Vector2.zero;
                Vector2 v = Vector2.zero;
                {
                    if (Raw(UnityEngine.InputSystem.Key.W) || Raw(UnityEngine.InputSystem.Key.UpArrow)) v.y += 1;
                    if (Raw(UnityEngine.InputSystem.Key.S) || Raw(UnityEngine.InputSystem.Key.DownArrow)) v.y -= 1;
                    if (Raw(UnityEngine.InputSystem.Key.D) || Raw(UnityEngine.InputSystem.Key.RightArrow)) v.x += 1;
                    if (Raw(UnityEngine.InputSystem.Key.A) || Raw(UnityEngine.InputSystem.Key.LeftArrow)) v.x -= 1;
                }
                if (G != null) { var s = G.leftStick.ReadValue(); if (s.sqrMagnitude > v.sqrMagnitude) v = s; }
                return Vector2.ClampMagnitude(v, 1);
            }
        }
        public static float Throttle
        {
            get
            {
                if (Blocked) return 0;
                if (AutoOn) return AutoThrottle;
                float t = Move.y;
                if (G != null) { float g = G.rightTrigger.ReadValue() - G.leftTrigger.ReadValue(); if (Mathf.Abs(g) > Mathf.Abs(t)) t = g; }
                return t;
            }
        }
        public static float Steer => AutoOn ? AutoSteer : Move.x;
        public static Vector2 Look
        {
            get
            {
                Vector2 v = Vector2.zero;
                if (M != null) v += M.delta.ReadValue() * 0.08f;
                try { var lg = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")); if (v.sqrMagnitude < 0.0001f) v += lg * 2f; } catch { }
                if (G != null) v += G.rightStick.ReadValue() * 3f;
                return v;
            }
        }
        public static bool Sprint => (AutoOn && AutoNitro) || Key(UnityEngine.InputSystem.Key.LeftShift) || (!Blocked && G != null && G.buttonSouth.isPressed);
        public static bool Handbrake => Key(UnityEngine.InputSystem.Key.Space) || (!Blocked && G != null && G.buttonEast.isPressed);
        public static bool Jump => Down(UnityEngine.InputSystem.Key.Space) || (!Blocked && G != null && G.buttonEast.wasPressedThisFrame);
        public static bool EnterExit => Down(UnityEngine.InputSystem.Key.F) || (!Blocked && G != null && G.buttonNorth.wasPressedThisFrame);
        public static bool Interact => AutoInteract || Down(UnityEngine.InputSystem.Key.E) || (!Blocked && G != null && G.buttonWest.wasPressedThisFrame);
        public static bool Aim => !Blocked && ((M != null && M.rightButton.isPressed) || (G != null && G.leftShoulder.isPressed));
        public static bool Fire => !Blocked && ((M != null && M.leftButton.wasPressedThisFrame) || LegacyMouseDown(0) || (G != null && G.rightShoulder.wasPressedThisFrame));
        public static bool Radio => Down(UnityEngine.InputSystem.Key.Q) || (!Blocked && G != null && G.dpad.right.wasPressedThisFrame);
        public static bool Horn => Key(UnityEngine.InputSystem.Key.H) || (!Blocked && G != null && G.leftStickButton.isPressed);
        public static bool Reset => Down(UnityEngine.InputSystem.Key.R) || (!Blocked && G != null && G.dpad.down.wasPressedThisFrame);
        public static bool Pause => DownRaw(UnityEngine.InputSystem.Key.Escape) || (G != null && G.startButton.wasPressedThisFrame);
        public static bool WeaponSwitch => Down(UnityEngine.InputSystem.Key.Tab) || (!Blocked && G != null && G.dpad.up.wasPressedThisFrame);
        public static bool Skip => DownRaw(UnityEngine.InputSystem.Key.Space) || DownRaw(UnityEngine.InputSystem.Key.Enter) || DownRaw(UnityEngine.InputSystem.Key.E) || (G != null && G.buttonSouth.wasPressedThisFrame);
    }
}
