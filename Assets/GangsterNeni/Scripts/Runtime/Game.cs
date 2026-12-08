using System.Collections;
using CesiumForUnity;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GangsterNeni
{
    public partial class Game : MonoBehaviour
    {
        public static Game I;
        public float sugarRush, nitro = 1f, heat, heatFlash, lastHeatTime; public int money = 1987; public bool introDone, tilesFailed, busy;
        public Vector3? objectivePos; public int Wanted => Mathf.Clamp(Mathf.FloorToInt(heat), 0, 5);
        public CesiumGeoreference georef; public Cesium3DTileset tiles; public RoadNetwork roads; public CamRig cam; public Hero hero;
        public Light sun; Volume post; ColorAdjustments colorAdj; public bool paused;

        void Awake() { I = this; Application.targetFrameRate = 60; }

        IEnumerator Start()
        {
            Layers.SetupCollisionMatrix();
            SetupLighting();
            SetupCamera();
            post = Fx.Post(); colorAdj = Fx.ColorAdj(post);
            Fx.Snow(cam.transform);
            new GameObject("HUD").AddComponent<Hud>(); new GameObject("Radio").AddComponent<Radio>();
            SetupCesium();
            var rgo = new GameObject("RoadNetwork"); roads = rgo.AddComponent<RoadNetwork>(); roads.tileset = tiles; roads.flatFallback = tilesFailed;
            yield return Intro();
            StartCoroutine(Spawner());
            StartCoroutine(RunMission(Missions.Sugar()));
        }

        void SetupLighting()
        {
            sun = FindFirstObjectByType<Light>();
            if (!sun || sun.type != LightType.Directional) sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = new Color(1f, 0.72f, 0.48f); sun.intensity = 1.6f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(9f, 228f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.78f); RenderSettings.ambientEquatorColor = new Color(0.55f, 0.48f, 0.45f); RenderSettings.ambientGroundColor = new Color(0.25f, 0.24f, 0.25f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.0009f; RenderSettings.fogColor = new Color(0.72f, 0.7f, 0.74f);
            var sky = new Material(Shader.Find("Skybox/Procedural")); sky.SetFloat("_SunSize", 0.06f); sky.SetFloat("_AtmosphereThickness", 1.3f); sky.SetColor("_SkyTint", new Color(0.6f, 0.6f, 0.7f)); sky.SetColor("_GroundColor", new Color(0.4f, 0.38f, 0.4f)); sky.SetFloat("_Exposure", 1.1f);
            RenderSettings.skybox = sky; RenderSettings.sun = sun;
        }

        void SetupCamera()
        {
            var c = Camera.main; if (!c) { c = new GameObject("Main Camera").AddComponent<Camera>(); c.tag = "MainCamera"; c.gameObject.AddComponent<AudioListener>(); }
            c.nearClipPlane = 0.3f; c.farClipPlane = 30000f; c.fieldOfView = 62f;
            var data = c.GetComponent<UniversalAdditionalCameraData>() ?? c.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cam = c.GetComponent<CamRig>() ?? c.gameObject.AddComponent<CamRig>();
        }

        void SetupCesium()
        {
            georef = FindFirstObjectByType<CesiumGeoreference>();
            if (!georef) georef = new GameObject("CesiumGeoreference").AddComponent<CesiumGeoreference>();
            georef.SetOriginLongitudeLatitudeHeight(Geo.OriginLon, Geo.OriginLat, Geo.OriginHeight);
            tiles = FindFirstObjectByType<Cesium3DTileset>();
            string token = Geo.LoadToken();
            if (string.IsNullOrEmpty(token) && (!tiles || string.IsNullOrEmpty(tiles.ionAccessToken))) { tilesFailed = true; Debug.LogWarning("[GN] No Cesium token: fallback mode"); if (tiles) tiles.gameObject.SetActive(false); return; }
            if (!tiles) { var t = new GameObject("Google Photorealistic 3D Tiles"); t.transform.SetParent(georef.transform, false); tiles = t.AddComponent<Cesium3DTileset>(); }
            tiles.gameObject.layer = Layers.Tiles;
            tiles.tilesetSource = CesiumDataSource.FromCesiumIon; tiles.ionAssetID = 2275207;
            if (!string.IsNullOrEmpty(token)) tiles.ionAccessToken = token;
            tiles.showCreditsOnScreen = true;
            Fidelity.Apply(tiles, Fidelity.Current);
            Cesium3DTileset.OnCesium3DTilesetLoadFailure += d => { Debug.LogWarning("[GN] Tileset load failure: " + d.message); if (!tilesFailed) StartCoroutine(GoFallback()); };
        }

        public IEnumerator GoFallback()
        {
            tilesFailed = true; Hud.I?.Subtitle("3D tiles unavailable: fallback Budapest (OSM)", 4f);
            if (tiles) tiles.gameObject.SetActive(false);
            roads.flatFallback = true; roads.SetVisible(true);
            var danube = GameObject.CreatePrimitive(PrimitiveType.Plane); danube.name = "FallbackDanube"; Destroy(danube.GetComponent<Collider>());
            danube.transform.position = new Vector3(-300, -1.5f, 0); danube.transform.localScale = new Vector3(40, 1, 600);
            danube.GetComponent<Renderer>().sharedMaterial = Mat.Color(new Color(0.15f, 0.25f, 0.3f), 0.9f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name = "FallbackGround"; ground.transform.position = new Vector3(0, -2f, 0); ground.transform.localScale = Vector3.one * 1000; ground.layer = Layers.Tiles;
            ground.GetComponent<Renderer>().sharedMaterial = Mat.Color(new Color(0.85f, 0.87f, 0.9f), 0.2f);
            yield return null;
        }

        public void AddHeat(float h) { heat = Mathf.Clamp(heat + h, 0, 5.99f); heatFlash = 2f; lastHeatTime = Time.time; }
        public void OnEnteredCar(ArcadeCar c) { }
        public void OnPlayerCarExploded(ArcadeCar c) { if (hero && hero.car == c) { hero.Exit(); hero.health = Mathf.Max(10, hero.health - 40); Hud.I?.Big("WASTED?", "Nope. Néni says get up.", 2.5f, new Color(0.8f, 0.1f, 0.1f)); } }
        public void Rescue() { if (hero && hero.car) hero.car.ResetToRoad(); else if (hero && roads && roads.Nearest(hero.transform.position, out var p, out _)) { hero.cc.enabled = false; hero.transform.position = p + Vector3.up; hero.cc.enabled = true; } }
    }
}
