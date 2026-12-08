using UnityEngine;

namespace GangsterNeni
{
    // Original props: Cognition x Unity billboard, Puzl CowOrKing sign, Christmas market stalls.
    public static class Props
    {
        static Font F => Resources.Load<Font>("Fonts/Bangers-Regular");
        public static TextMesh Text(Transform p, Vector3 lp, string s, float size, Color c, Quaternion rot)
        {
            var go = new GameObject("Text"); go.transform.SetParent(p, false); go.transform.localPosition = lp; go.transform.localRotation = rot;
            var tm = go.AddComponent<TextMesh>(); tm.text = s; tm.font = F; tm.fontSize = 96; tm.characterSize = size; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = c;
            go.GetComponent<MeshRenderer>().sharedMaterial = F ? F.material : null;
            return tm;
        }
        static Transform Root(string n, Vector3 pos, Vector3 facing, float groundY)
        {
            var r = new GameObject(n).transform; pos.y = groundY; r.position = pos; facing.y = 0; r.rotation = Quaternion.LookRotation(facing.normalized); return r;
        }

        public static void Billboard(Vector3 pos, Vector3 facing, float groundY)
        {
            var r = Root("Billboard_CognitionXUnity", pos, facing, groundY);
            var steel = Mat.Color(new Color(0.3f, 0.3f, 0.32f), 0.5f, 0.8f);
            Prim.Box(r, new Vector3(-4, 4, 0), new Vector3(0.4f, 8, 0.4f), steel, true); Prim.Box(r, new Vector3(4, 4, 0), new Vector3(0.4f, 8, 0.4f), steel, true);
            Prim.Box(r, new Vector3(0, 9.5f, 0), new Vector3(13, 4.6f, 0.3f), Mat.Color(new Color(0.06f, 0.06f, 0.08f)), true, "Board");
            Prim.Box(r, new Vector3(0, 9.5f, 0.16f), new Vector3(12.4f, 4.0f, 0.02f), Mat.Emissive(new Color(0.08f, 0.1f, 0.25f), 0.8f), false, "Panel");
            var back = Quaternion.Euler(0, 180, 0);
            Text(r, new Vector3(0, 10.4f, 0.2f), "COGNITION  ×  UNITY", 0.16f, Color.white, back);
            Text(r, new Vector3(0, 8.9f, 0.2f), "Devin × Unity Meetup · Budapest", 0.08f, Game.Gold, back);
            Text(r, new Vector3(0, 8.1f, 0.2f), "\"Your AI teammate shipped this game.\"", 0.06f, new Color(0.8f, 0.85f, 1f), back);
            var l = new GameObject("BillboardLight").AddComponent<Light>(); l.transform.SetParent(r, false); l.transform.localPosition = new Vector3(0, 6.5f, 3f); l.transform.localRotation = Quaternion.Euler(-30, 180, 0);
            l.type = LightType.Spot; l.range = 18; l.spotAngle = 80; l.intensity = 25; l.color = new Color(1f, 0.9f, 0.75f);
            Layers.SetRecursive(r.gameObject, Layers.Walls);
        }

        public static void Venue(Vector3 pos, Vector3 facing, float groundY)
        {
            var r = Root("Puzl_CowOrKing", pos, facing, groundY);
            Prim.Box(r, new Vector3(0, 3.6f, 0), new Vector3(6f, 1.3f, 0.2f), Mat.Color(new Color(0.95f, 0.85f, 0.1f)), true, "Sign");
            var back = Quaternion.Euler(0, 180, 0);
            Text(r, new Vector3(0, 3.75f, 0.12f), "PUZL CowOrKing", 0.09f, new Color(0.1f, 0.1f, 0.1f), back);
            Text(r, new Vector3(0, 3.2f, 0.12f), "Lajos utca 126 · Óbuda", 0.04f, new Color(0.15f, 0.15f, 0.15f), back);
            var lamp = new GameObject("VenueGlow").AddComponent<Light>(); lamp.transform.SetParent(r, false); lamp.transform.localPosition = new Vector3(0, 2.5f, 2f); lamp.type = LightType.Point; lamp.range = 10; lamp.intensity = 6; lamp.color = new Color(1f, 0.8f, 0.4f);
            for (int i = 0; i < 3; i++) Ped.Create(r.position + r.forward * (2.5f + i) + r.right * (i - 1) * 1.5f + Vector3.up, false);
        }

        public static void Market(Vector3 pos, Vector3 facing, float groundY)
        {
            var r = Root("ChristmasMarket", pos, facing, groundY);
            var wood = Mat.Color(new Color(0.45f, 0.28f, 0.15f), 0.2f); var roof = Mat.Color(new Color(0.65f, 0.08f, 0.08f), 0.3f);
            for (int i = -1; i <= 1; i++)
            {
                var s = new GameObject("Stall" + i).transform; s.SetParent(r, false); s.localPosition = new Vector3(i * 5.5f, 0, 0);
                Prim.Box(s, new Vector3(0, 1.4f, 0), new Vector3(4.5f, 2.8f, 2.5f), wood, true);
                var rf = Prim.Box(s, new Vector3(0, 3.2f, 0), new Vector3(5f, 0.2f, 3.2f), roof); rf.transform.localEulerAngles = new Vector3(-12, 0, 0);
                for (int b = 0; b < 8; b++) Prim.Shape(PrimitiveType.Sphere, s, new Vector3(-2.2f + b * 0.63f, 2.85f, -1.35f), Vector3.one * 0.12f, Mat.Emissive(b % 2 == 0 ? new Color(1f, 0.8f, 0.3f) : new Color(1f, 0.3f, 0.2f), 4f));
            }
            Text(r, new Vector3(0, 3.9f, -1.6f), "KÜRTŐSKALÁCS", 0.07f, Game.Gold, Quaternion.identity);
            Prim.Shape(PrimitiveType.Cylinder, r, new Vector3(0.8f, 2.9f, -1.4f), new Vector3(0.2f, 0.4f, 0.2f), Mat.Color(new Color(0.85f, 0.55f, 0.2f)), new Vector3(0, 0, 90), "Spit");
            var tree = new GameObject("Tree").transform; tree.SetParent(r, false); tree.localPosition = new Vector3(-12, 0, -4);
            var green = Mat.Color(new Color(0.08f, 0.3f, 0.12f));
            for (int k = 0; k < 4; k++) Prim.Shape(PrimitiveType.Capsule, tree, new Vector3(0, 2 + k * 1.8f, 0), new Vector3(3.2f - k * 0.7f, 1.2f, 3.2f - k * 0.7f), green);
            Prim.Shape(PrimitiveType.Sphere, tree, new Vector3(0, 9.4f, 0), Vector3.one * 0.7f, Mat.Emissive(new Color(1f, 0.85f, 0.2f), 6f));
            var l = new GameObject("MarketGlow").AddComponent<Light>(); l.transform.SetParent(r, false); l.transform.localPosition = new Vector3(0, 3.5f, -4f); l.type = LightType.Point; l.range = 22; l.intensity = 10; l.color = new Color(1f, 0.75f, 0.4f);
            for (int i = 0; i < 6; i++) Ped.Create(r.position - r.forward * (4 + i % 3 * 2) + r.right * (i - 3) * 2f + Vector3.up, false);
        }
    }
}
