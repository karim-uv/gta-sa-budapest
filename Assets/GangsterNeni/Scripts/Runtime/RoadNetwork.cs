using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using CesiumForUnity;
using Unity.Mathematics;
using UnityEngine;

namespace GangsterNeni
{
    [Serializable] public class OsmWay { public long id; public string t; public string n; public int l; public int b; public int ly; public int tu; public float[] p; }
    [Serializable] public class OsmRoads { public double[] origin; public OsmWay[] ways; }
    [Serializable] public class OsmBuilding { public long id; public float h; public float[] p; }
    [Serializable] public class OsmBuildings { public double[] origin; public OsmBuilding[] buildings; }

    // Invisible, smoothed road ribbons built from committed OSM centrelines; heights sampled from the Cesium tileset.
    public class RoadNetwork : MonoBehaviour
    {
        public static RoadNetwork I;
        public class Seg { public OsmWay way; public int start, end; public bool built; public GameObject go; }
        public class Node { public Vector2 xz; public float h = float.NaN; public bool queued; }

        public List<OsmWay> ways = new List<OsmWay>();
        public List<Node[]> wayNodes = new List<Node[]>();
        public OsmBuildings buildings;
        readonly Dictionary<Vector2Int, List<(int w, int i)>> grid = new Dictionary<Vector2Int, List<(int, int)>>();
        const float Cell = 100f;
        public Cesium3DTileset tileset;
        public bool flatFallback;
        public int sampledCount, builtCount;
        public bool busy;
        Material roadMat;
        public bool visibleRoads;
        readonly List<MeshRenderer> renderers = new List<MeshRenderer>();
        readonly HashSet<Vector2Int> builtWallCells = new HashSet<Vector2Int>();
        readonly Dictionary<Vector2Int, List<int>> bGrid = new Dictionary<Vector2Int, List<int>>();
        Transform roadRoot, wallRoot;

        public static float LaneWidth = 3.5f;

        void Awake()
        {
            I = this;
            var roads = JsonUtility.FromJson<OsmRoads>(Resources.Load<TextAsset>("osm_roads").text);
            buildings = JsonUtility.FromJson<OsmBuildings>(Resources.Load<TextAsset>("osm_buildings").text);
            foreach (var w in roads.ways)
            {
                if (w.tu == 1 || w.t == "pedestrian") continue;
                int wi = ways.Count; ways.Add(w);
                var nodes = new Node[w.p.Length / 2];
                for (int i = 0; i < nodes.Length; i++)
                {
                    nodes[i] = new Node { xz = new Vector2(w.p[i * 2], w.p[i * 2 + 1]) };
                    var c = CellOf(nodes[i].xz);
                    if (!grid.TryGetValue(c, out var list)) grid[c] = list = new List<(int, int)>();
                    list.Add((wi, i));
                }
                wayNodes.Add(nodes);
            }
            for (int b = 0; b < buildings.buildings.Length; b++)
            {
                var p = buildings.buildings[b].p; if (p.Length < 6) continue;
                var c = CellOf(new Vector2(p[0], p[1]));
                if (!bGrid.TryGetValue(c, out var l)) bGrid[c] = l = new List<int>();
                l.Add(b);
            }
            roadRoot = new GameObject("Roads").transform; roadRoot.SetParent(transform);
            wallRoot = new GameObject("Walls").transform; wallRoot.SetParent(transform);
            roadMat = Mat.Color(new Color(0.22f, 0.23f, 0.25f), 0.55f);
        }

        static Vector2Int CellOf(Vector2 xz) => new Vector2Int(Mathf.FloorToInt(xz.x / Cell), Mathf.FloorToInt(xz.y / Cell));
        public float Width(OsmWay w) => Mathf.Max(5.5f, w.l * LaneWidth + 1.5f);

        public bool AreaReady(Vector3 pos, float radius)
        {
            var c0 = CellOf(new Vector2(pos.x - radius, pos.z - radius)); var c1 = CellOf(new Vector2(pos.x + radius, pos.z + radius));
            for (int x = c0.x; x <= c1.x; x++) for (int y = c0.y; y <= c1.y; y++)
                if (grid.TryGetValue(new Vector2Int(x, y), out var l)) foreach (var (w, i) in l) if (float.IsNaN(wayNodes[w][i].h)) return false;
            return true;
        }

        // Nearest road node with a known height.
        public bool Nearest(Vector3 pos, out Vector3 point, out Vector3 dir, bool requireHeight = true, string nameFilter = null)
        {
            point = pos; dir = Vector3.forward; float best = float.MaxValue; bool found = false;
            var c = CellOf(new Vector2(pos.x, pos.z));
            for (int r = 0; r < 12 && !found; r++)
                for (int x = c.x - r; x <= c.x + r; x++) for (int y = c.y - r; y <= c.y + r; y++)
                {
                    if (Mathf.Max(Mathf.Abs(x - c.x), Mathf.Abs(y - c.y)) != r) continue;
                    if (!grid.TryGetValue(new Vector2Int(x, y), out var l)) continue;
                    foreach (var (w, i) in l)
                    {
                        var n = wayNodes[w][i];
                        if (requireHeight && (float.IsNaN(n.h) || float.IsInfinity(n.h))) continue;
                        if (nameFilter != null && !ways[w].n.Contains(nameFilter)) continue;
                        if (ways[w].t == "service" && nameFilter == null) continue;
                        float d = (n.xz - new Vector2(pos.x, pos.z)).sqrMagnitude;
                        if (d < best)
                        {
                            best = d; found = true;
                            point = new Vector3(n.xz.x, float.IsNaN(n.h) || float.IsInfinity(n.h) ? 0 : n.h, n.xz.y);
                            var nodes = wayNodes[w]; int j = i < nodes.Length - 1 ? i + 1 : i - 1;
                            var d2 = nodes[j].xz - n.xz; if (j < i) d2 = -d2;
                            dir = new Vector3(d2.x, 0, d2.y).normalized;
                        }
                    }
                }
            return found;
        }

        // Sample heights for all road nodes within radius of pos, then build ribbons and walls there.
        public IEnumerator PrepareArea(Vector3 pos, float radius)
        {
            while (busy) yield return null;
            busy = true;
            var todo = new List<Node>();
            var c0 = CellOf(new Vector2(pos.x - radius, pos.z - radius)); var c1 = CellOf(new Vector2(pos.x + radius, pos.z + radius));
            for (int x = c0.x; x <= c1.x; x++) for (int y = c0.y; y <= c1.y; y++)
                if (grid.TryGetValue(new Vector2Int(x, y), out var l)) foreach (var (w, i) in l) { var n = wayNodes[w][i]; if (float.IsNaN(n.h) && !n.queued) { n.queued = true; todo.Add(n); } }
            const int batch = 300;
            for (int s = 0; s < todo.Count; s += batch)
            {
                var part = todo.GetRange(s, Mathf.Min(batch, todo.Count - s));
                if (flatFallback || tileset == null || !tileset.isActiveAndEnabled) { foreach (var n in part) n.h = 0; continue; }
                var llh = new double3[part.Count];
                for (int i = 0; i < part.Count; i++)
                {
                    var g = Geo.ToLLH(new Vector3(part[i].xz.x, 0, part[i].xz.y));
                    llh[i] = new double3(g.x, g.y, 200);
                }
                Task<CesiumSampleHeightResult> task = tileset.SampleHeightMostDetailed(llh);
                float t0 = Time.realtimeSinceStartup;
                while (!task.IsCompleted && Time.realtimeSinceStartup - t0 < 25f) yield return null;
                if (task.IsCompleted && !task.IsFaulted && task.Result != null)
                {
                    var r = task.Result;
                    for (int i = 0; i < part.Count; i++)
                        part[i].h = r.sampleSuccess[i] ? Geo.ToUnity(r.longitudeLatitudeHeightPositions[i].y, r.longitudeLatitudeHeightPositions[i].x, r.longitudeLatitudeHeightPositions[i].z).y : float.NaN;
                }
                foreach (var n in part) if (float.IsNaN(n.h)) n.h = float.NegativeInfinity; // mark failed; filled by neighbours
                foreach (var n in part) if (!float.IsInfinity(n.h) && (n.h < -80f || n.h > 400f)) n.h = float.NegativeInfinity;
                sampledCount += part.Count;
            }
            BuildAround(pos, radius + 50);
            busy = false;
        }

        readonly HashSet<int> builtWays = new HashSet<int>();
        void BuildAround(Vector3 pos, float radius)
        {
            var c0 = CellOf(new Vector2(pos.x - radius, pos.z - radius)); var c1 = CellOf(new Vector2(pos.x + radius, pos.z + radius));
            var cand = new HashSet<int>();
            for (int x = c0.x; x <= c1.x; x++) for (int y = c0.y; y <= c1.y; y++)
            {
                if (grid.TryGetValue(new Vector2Int(x, y), out var l)) foreach (var (w, i) in l) cand.Add(w);
                var cell = new Vector2Int(x, y);
                if (!builtWallCells.Contains(cell) && bGrid.TryGetValue(cell, out var bl)) { builtWallCells.Add(cell); BuildWalls(bl); }
            }
            foreach (var w in cand) if (!builtWays.Contains(w)) BuildWay(w);
        }

        void BuildWay(int wi)
        {
            var nodes = wayNodes[wi]; var way = ways[wi];
            // only build fully sampled runs
            int n = nodes.Length;
            var h = new float[n];
            bool any = false;
            for (int i = 0; i < n; i++) { h[i] = nodes[i].h; if (!float.IsNaN(h[i]) && !float.IsInfinity(h[i])) any = true; }
            for (int i = 0; i < n; i++) if (float.IsNaN(nodes[i].h)) return; // not sampled yet
            if (!any) { for (int i = 0; i < n; i++) { h[i] = 0; nodes[i].h = 0; } }
            // fill failed samples from neighbours
            for (int i = 0; i < n; i++) if (float.IsInfinity(h[i])) { int a = i - 1; while (a >= 0 && float.IsInfinity(h[a])) a--; int b = i + 1; while (b < n && float.IsInfinity(h[b])) b++; h[i] = a >= 0 && b < n ? (h[a] + h[b]) / 2 : a >= 0 ? h[a] : b < n ? h[b] : 0; }
            // median filter (removes parked cars / trees / lamps melted into the mesh)
            var m = (float[])h.Clone();
            for (int i = 0; i < n; i++)
            {
                var win = new List<float>(); for (int k = Mathf.Max(0, i - 2); k <= Mathf.Min(n - 1, i + 2); k++) win.Add(h[k]);
                win.Sort(); m[i] = win[win.Count / 2];
                m[i] = Mathf.Min(m[i], win[0] + 1.5f); // bias low: spikes are always upward
            }
            if (way.b == 1 && n >= 2) for (int i = 1; i < n - 1; i++) m[i] = Mathf.Lerp(m[0], m[n - 1], i / (float)(n - 1)) + (way.ly > 0 ? 0 : 0);
            // densify to <= 6 m segments, cap slope, smooth
            var pts = new List<Vector3>();
            for (int i = 0; i < n - 1; i++)
            {
                var a = new Vector3(nodes[i].xz.x, m[i], nodes[i].xz.y); var b = new Vector3(nodes[i + 1].xz.x, m[i + 1], nodes[i + 1].xz.y);
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 6f));
                for (int s = 0; s < steps; s++) pts.Add(Vector3.Lerp(a, b, s / (float)steps));
            }
            pts.Add(new Vector3(nodes[n - 1].xz.x, m[n - 1], nodes[n - 1].xz.y));
            for (int pass = 0; pass < 3; pass++)
                for (int i = 1; i < pts.Count - 1; i++) { var p = pts[i]; p.y = (pts[i - 1].y + p.y * 2 + pts[i + 1].y) / 4; pts[i] = p; }
            for (int i = 1; i < pts.Count; i++)
            {
                float d = Vector2.Distance(new Vector2(pts[i].x, pts[i].z), new Vector2(pts[i - 1].x, pts[i - 1].z));
                float maxDy = d * 0.14f; var p = pts[i]; p.y = Mathf.Clamp(p.y, pts[i - 1].y - maxDy, pts[i - 1].y + maxDy); pts[i] = p;
            }
            for (int i = 0; i < n; i++) nodes[i].h = m[i];
            builtWays.Add(wi);
            var go = new GameObject("Road_" + way.id + "_" + way.n);
            go.transform.SetParent(roadRoot, false);
            go.layer = Layers.Roads;
            var mesh = Ribbon(pts, Width(way));
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = roadMat; mr.enabled = visibleRoads; renderers.Add(mr);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            builtCount++;
        }

        static Mesh Ribbon(List<Vector3> pts, float width)
        {
            var v = new List<Vector3>(); var tri = new List<int>(); var uv = new List<Vector2>();
            float along = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                var fwd = (i < pts.Count - 1 ? pts[i + 1] - pts[i] : pts[i] - pts[i - 1]); fwd.y = 0;
                if (i > 0 && i < pts.Count - 1) { var f2 = pts[i] - pts[i - 1]; f2.y = 0; fwd = fwd.normalized + f2.normalized; }
                var right = Vector3.Cross(Vector3.up, fwd.normalized).normalized * (width / 2 + 1f); // +1 m overlap for junctions
                if (i > 0) along += Vector3.Distance(pts[i], pts[i - 1]);
                v.Add(pts[i] - right + Vector3.up * 0.12f); v.Add(pts[i] + right + Vector3.up * 0.12f);
                uv.Add(new Vector2(0, along / 8)); uv.Add(new Vector2(1, along / 8));
                if (i > 0) { int b = v.Count - 4; tri.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); }
            }
            // end caps (disc-ish) to blend junctions
            var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetTriangles(tri, 0); mesh.SetUVs(0, uv); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        void BuildWalls(List<int> list)
        {
            foreach (var bi in list)
            {
                var b = buildings.buildings[bi]; var p = b.p; int n = p.Length / 2; if (n < 3) continue;
                float baseY = -5;
                if (Nearest(new Vector3(p[0], 0, p[1]), out var rp, out _, true)) baseY = rp.y - 4;
                var v = new List<Vector3>(); var tri = new List<int>();
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    var a = new Vector3(p[i * 2], baseY, p[i * 2 + 1]); var c = new Vector3(p[j * 2], baseY, p[j * 2 + 1]);
                    int k = v.Count; v.Add(a); v.Add(c); v.Add(a + Vector3.up * (b.h + 4)); v.Add(c + Vector3.up * (b.h + 4));
                    tri.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3, k, k + 1, k + 2, k + 1, k + 3, k + 2 });
                }
                var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds();
                var go = new GameObject("Wall_" + b.id); go.layer = Layers.Walls; go.transform.SetParent(wallRoot, false);
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                wallsData.Add((go, b, baseY));
            }
        }
        public readonly List<(GameObject go, OsmBuilding b, float baseY)> wallsData = new List<(GameObject, OsmBuilding, float)>();

        public void SetVisible(bool v) { visibleRoads = v; foreach (var r in renderers) if (r) r.enabled = v; }
        public Material RoadMaterial => roadMat;
    }
}
