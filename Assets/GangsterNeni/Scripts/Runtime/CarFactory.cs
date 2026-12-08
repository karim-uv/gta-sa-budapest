using UnityEngine;

namespace GangsterNeni
{
    // Original boxy SA-style cars from primitives. "Bravura" = rusty two-door coupe.
    public static class CarFactory
    {
        public static ArcadeCar Make(Vector3 pos, Quaternion rot, string model, Color paint, bool police = false)
        {
            var go = new GameObject(model); go.layer = Layers.Vehicle; go.transform.SetPositionAndRotation(pos, rot);
            go.AddComponent<Rigidbody>();
            var car = go.AddComponent<ArcadeCar>(); car.modelName = model; car.isPolice = police;
            var body = new GameObject("Body").transform; body.SetParent(go.transform, false); car.body = body;
            var pm = Mat.Color(paint, 0.6f, 0.3f); var glass = Mat.Color(new Color(0.1f, 0.14f, 0.18f), 0.95f, 0.2f);
            var dark = Mat.Color(new Color(0.08f, 0.08f, 0.08f)); var chrome = Mat.Color(new Color(0.7f, 0.7f, 0.72f), 0.9f, 1f);
            Prim.Box(body, new Vector3(0, 0.55f, 0), new Vector3(1.8f, 0.55f, 4.3f), pm, false, "Chassis");
            Prim.Box(body, new Vector3(0, 1.05f, -0.25f), new Vector3(1.6f, 0.5f, 2.1f), pm, false, "Cabin");
            Prim.Box(body, new Vector3(0, 1.05f, 0.83f), new Vector3(1.5f, 0.42f, 0.05f), glass, false, "Windshield").transform.localEulerAngles = new Vector3(-30, 0, 0);
            Prim.Box(body, new Vector3(0, 1.05f, -1.33f), new Vector3(1.5f, 0.42f, 0.05f), glass, false, "RearGlass");
            Prim.Box(body, new Vector3(0.81f, 1.05f, -0.25f), new Vector3(0.02f, 0.38f, 1.9f), glass, false, "WinR");
            Prim.Box(body, new Vector3(-0.81f, 1.05f, -0.25f), new Vector3(0.02f, 0.38f, 1.9f), glass, false, "WinL");
            Prim.Box(body, new Vector3(0, 0.45f, 2.17f), new Vector3(1.85f, 0.2f, 0.1f), chrome, false, "BumperF");
            Prim.Box(body, new Vector3(0, 0.45f, -2.17f), new Vector3(1.85f, 0.2f, 0.1f), chrome, false, "BumperR");
            var hl = Mat.Emissive(new Color(1f, 0.95f, 0.8f), 3f); var tl = Mat.Emissive(new Color(1f, 0.1f, 0.05f), 2f);
            Prim.Box(body, new Vector3(-0.6f, 0.65f, 2.16f), new Vector3(0.35f, 0.18f, 0.05f), hl); Prim.Box(body, new Vector3(0.6f, 0.65f, 2.16f), new Vector3(0.35f, 0.18f, 0.05f), hl);
            Prim.Box(body, new Vector3(-0.65f, 0.65f, -2.16f), new Vector3(0.3f, 0.15f, 0.05f), tl); Prim.Box(body, new Vector3(0.65f, 0.65f, -2.16f), new Vector3(0.3f, 0.15f, 0.05f), tl);
            if (police)
            {
                Prim.Box(body, new Vector3(0, 0.62f, 0), new Vector3(1.82f, 0.2f, 4.32f), Mat.Color(Color.white), false, "Stripe");
                Prim.Box(body, new Vector3(-0.35f, 1.36f, -0.2f), new Vector3(0.6f, 0.12f, 0.25f), Mat.Emissive(Color.red, 2f), false, "BarR");
                Prim.Box(body, new Vector3(0.35f, 1.36f, -0.2f), new Vector3(0.6f, 0.12f, 0.25f), Mat.Emissive(Color.blue, 2f), false, "BarB");
            }
            else if (model == "Bravura")
            {
                var rust = Mat.Color(new Color(0.45f, 0.22f, 0.1f), 0.1f);
                Prim.Box(body, new Vector3(0.91f, 0.5f, 1.2f), new Vector3(0.02f, 0.3f, 0.6f), rust, false, "Rust1");
                Prim.Box(body, new Vector3(-0.5f, 0.83f, 1.6f), new Vector3(0.5f, 0.02f, 0.4f), rust, false, "Rust2");
            }
            var hlight = new GameObject("Headlight").AddComponent<Light>(); hlight.transform.SetParent(go.transform, false);
            hlight.transform.localPosition = new Vector3(0, 0.7f, 2.3f); hlight.transform.localEulerAngles = new Vector3(8, 0, 0);
            hlight.type = LightType.Spot; hlight.range = 35; hlight.spotAngle = 70; hlight.intensity = 6; hlight.color = new Color(1f, 0.95f, 0.85f);
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * 0.85f, z = (i < 2 ? 1 : -1) * 1.35f;
                var w = new GameObject("Wheel" + i).transform; w.SetParent(go.transform, false); w.localPosition = new Vector3(x, 0.35f, z);
                Prim.Shape(PrimitiveType.Cylinder, w, Vector3.zero, new Vector3(0.68f, 0.13f, 0.68f), dark, new Vector3(0, 0, 90));
                Prim.Shape(PrimitiveType.Cylinder, w, new Vector3(x > 0 ? 0.1f : -0.1f, 0, 0), new Vector3(0.4f, 0.04f, 0.4f), chrome, new Vector3(0, 0, 90));
                car.wheels[i] = w;
            }
            var col = go.AddComponent<BoxCollider>(); col.center = new Vector3(0, 0.85f, 0); col.size = new Vector3(1.8f, 1.0f, 4.3f);
            car.smoke = Fx.Particles(go.transform, new Vector3(0.5f, 0.35f, -2.25f), new Color(0.6f, 0.6f, 0.6f, 0.5f), 0, 0.5f, 0.6f, 1.6f, false, "Exhaust");
            car.fire = Fx.Particles(go.transform, new Vector3(0, 1f, 1.6f), new Color(1f, 0.5f, 0.1f, 0.9f), 50, 0.8f, 2f, 0.6f, true, "Fire"); car.fire.Stop();
            var eng = go.AddComponent<AudioSource>(); eng.clip = Sfx.Engine; eng.loop = true; eng.spatialBlend = 1f; eng.minDistance = 6; eng.volume = 0.15f; eng.Play(); car.engine = eng;
            Layers.SetRecursive(go, Layers.Vehicle);
            if (police || model != "Bravura") { } 
            return car;
        }
    }
}
