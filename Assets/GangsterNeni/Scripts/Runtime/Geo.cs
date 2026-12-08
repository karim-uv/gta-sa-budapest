using System.IO;
using CesiumForUnity;
using Unity.Mathematics;
using UnityEngine;

namespace GangsterNeni
{
    public struct Place
    {
        public string key, name, joke;
        public double lat, lon;       // spawn point (verified against OSM; see README)
        public double lookLat, lookLon; // landmark the camera should face on arrival
        public Place(string k, string n, double la, double lo, double lla, double llo, string j) { key = k; name = n; lat = la; lon = lo; lookLat = lla; lookLon = llo; joke = j; }
    }

    public static class Geo
    {
        // Fixed georeference origin, midway between Puzl and the Chain Bridge. Never moved at runtime.
        public const double OriginLat = 47.5173, OriginLon = 19.0446, OriginHeight = 148.0;

        public static readonly Place[] Places =
        {
            new Place("F1", "Puzl CowOrKing, Lajos utca", 47.535050, 19.043050, 47.535300, 19.042400, "Loading Óbuda... the trams are on time, so this is clearly a simulation."),
            new Place("F2", "Margaret Bridge", 47.514004, 19.045758, 47.5135, 19.0480, "Margaret Bridge: built 1876. CJ's car insurance: expired 1992."),
            new Place("F3", "Hungarian Parliament", 47.507600, 19.047400, 47.507100, 19.045600, "Parliament has 691 rooms. CJ has been told to wait outside all of them."),
            new Place("F4", "St Stephen's Basilica Christmas Market", 47.500850, 19.052350, 47.500815, 19.054015, "Chimney cake: a cylinder of sugar. Also a valid weapon in Hungary."),
            new Place("F5", "Chain Bridge (Pest side)", 47.499300, 19.046000, 47.498717, 19.042332, "The lions on the Chain Bridge have no tongues. CJ has no Hungarian. Even."),
            new Place("F6", "Fisherman's Bastion", 47.502200, 19.034800, 47.507100, 19.045600, "Fisherman's Bastion: zero fishermen. Zero bastions. All vibes."),
        };

        static CesiumGeoreference geo;
        public static CesiumGeoreference Georef => geo ? geo : (geo = Object.FindFirstObjectByType<CesiumGeoreference>());

        public static Vector3 ToUnity(double lat, double lon, double h)
        {
            var ecef = CesiumWgs84Ellipsoid.LongitudeLatitudeHeightToEarthCenteredEarthFixed(new double3(lon, lat, h));
            var u = Georef.TransformEarthCenteredEarthFixedPositionToUnity(ecef);
            return new Vector3((float)u.x, (float)u.y, (float)u.z);
        }
        public static double3 ToLLH(Vector3 p)
        {
            var ecef = Georef.TransformUnityPositionToEarthCenteredEarthFixed(new double3(p.x, p.y, p.z));
            return CesiumWgs84Ellipsoid.EarthCenteredEarthFixedToLongitudeLatitudeHeight(ecef);
        }
        public static Vector3 Flat(double lat, double lon) { var v = ToUnity(lat, lon, OriginHeight); v.y = 0; return v; }

        public static string LoadToken()
        {
            var env = System.Environment.GetEnvironmentVariable("CESIUM_ION_TOKEN");
            if (!string.IsNullOrWhiteSpace(env)) return env.Trim();
            foreach (var p in new[] { Path.Combine(Application.dataPath, "..", "cesium_token.txt"), Path.Combine(Application.dataPath, "..", "..", "cesium_token.txt") })
                if (File.Exists(p)) return File.ReadAllText(p).Trim();
            var ta = Resources.Load<TextAsset>("CesiumToken");
            if (ta) return ta.text.Trim();
            return "";
        }
    }
}
