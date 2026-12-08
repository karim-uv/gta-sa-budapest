"""Convert raw OSM XML tiles (tools/raw, not committed) into compact local-ENU JSON for the game.
Origin is fixed (see ORIGIN). Output: Assets/GangsterNeni/Resources/osm_roads.json, osm_buildings.json"""
import glob, json, math, os, sys
import xml.etree.ElementTree as ET

ORIGIN = (47.5173, 19.0446, 0.0)  # lat, lon (midway Puzl <-> Chain Bridge); never move
A = 6378137.0; F = 1 / 298.257223563; E2 = F * (2 - F)

def ecef(lat, lon, h=0.0):
    la, lo = math.radians(lat), math.radians(lon)
    n = A / math.sqrt(1 - E2 * math.sin(la) ** 2)
    return ((n + h) * math.cos(la) * math.cos(lo), (n + h) * math.cos(la) * math.sin(lo), (n * (1 - E2) + h) * math.sin(la))

O = ecef(*ORIGIN)
la0, lo0 = math.radians(ORIGIN[0]), math.radians(ORIGIN[1])
def enu(lat, lon):
    x, y, z = ecef(lat, lon)
    dx, dy, dz = x - O[0], y - O[1], z - O[2]
    e = -math.sin(lo0) * dx + math.cos(lo0) * dy
    n = -math.sin(la0) * math.cos(lo0) * dx - math.sin(la0) * math.sin(lo0) * dy + math.cos(la0) * dz
    return round(e, 2), round(n, 2)

ROAD_W = {"motorway": 2, "trunk": 3, "primary": 3, "secondary": 2, "tertiary": 2, "unclassified": 1, "residential": 1,
          "living_street": 1, "service": 1, "motorway_link": 1, "trunk_link": 1, "primary_link": 1, "secondary_link": 1, "tertiary_link": 1, "pedestrian": 1}
nodes, ways, seen = {}, {}, set()
for f in sorted(glob.glob(os.path.join(os.path.dirname(__file__), "raw", "*.osm"))):
    root = ET.parse(f).getroot()
    for n in root.iter("node"):
        nodes[n.get("id")] = (float(n.get("lat")), float(n.get("lon")))
    for w in root.iter("way"):
        wid = w.get("id")
        if wid in ways: continue
        tags = {t.get("k"): t.get("v") for t in w.iter("tag")}
        ways[wid] = (tags, [nd.get("ref") for nd in w.iter("nd")])

roads, buildings, named = [], [], {}
for wid, (tags, refs) in ways.items():
    pts = [nodes[r] for r in refs if r in nodes]
    if len(pts) < 2: continue
    hw = tags.get("highway")
    if "name" in tags and ("building" in tags or "tourism" in tags or "bridge" in tags or "amenity" in tags or "historic" in tags or "man_made" in tags or "place" in tags):
        c = (sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts))
        named.setdefault(tags["name"], []).append((wid, round(c[0], 6), round(c[1], 6), tags.get("building", ""), tags.get("addr:street", ""), tags.get("addr:housenumber", "")))
    if hw in ROAD_W and tags.get("area") != "yes" and tags.get("access") not in ("private", "no"):
        if hw == "service" and tags.get("service") in ("parking_aisle", "driveway"): continue
        lanes = tags.get("lanes")
        try: lanes = int(lanes.split(";")[0])
        except Exception: lanes = ROAD_W[hw]
        lanes = max(1, min(lanes, 6))
        p = []
        for la, lo in pts: p += list(enu(la, lo))
        roads.append({"id": int(wid), "t": hw, "n": tags.get("name", ""), "l": lanes, "b": 1 if tags.get("bridge") in ("yes", "viaduct") else 0,
                      "ly": int(tags.get("layer", "0").split(";")[0]) if tags.get("layer", "0").lstrip("-").split(";")[0].isdigit() else 0,
                      "tu": 1 if tags.get("tunnel") in ("yes", "building_passage") else 0, "p": p})
    elif "building" in tags and refs[0] == refs[-1] and tags.get("building") not in ("roof",):
        h = None
        for k in ("height", "building:height"):
            try: h = float(tags[k].replace("m", "").strip()); break
            except Exception: pass
        if h is None:
            try: h = float(tags.get("building:levels")) * 3.4 + 2
            except Exception: h = 15.0
        p = []
        for la, lo in pts[:-1]: p += list(enu(la, lo))
        buildings.append({"id": int(wid), "h": round(h, 1), "p": p})

out = os.path.join(os.path.dirname(__file__), "..", "Assets", "GangsterNeni", "Resources")
json.dump({"origin": list(ORIGIN), "ways": roads}, open(os.path.join(out, "osm_roads.json"), "w"), separators=(",", ":"))
json.dump({"origin": list(ORIGIN), "buildings": buildings}, open(os.path.join(out, "osm_buildings.json"), "w"), separators=(",", ":"))
print("roads", len(roads), "buildings", len(buildings))
for q in sys.argv[1:]:
    for k, v in named.items():
        if q.lower() in k.lower(): print(k, v[:3])
