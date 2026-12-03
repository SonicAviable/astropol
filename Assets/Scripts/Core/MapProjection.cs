using System;
using UnityEngine;

namespace NavalCommand.Core
{
    /// <summary>
    /// Меркатор в «градусных» мировых координатах: x = долгота, y = меркаторова широта в градусах.
    /// Проекция конформна, поэтому пеленг на экране совпадает с истинным.
    /// </summary>
    public static class MapProjection
    {
        public const double MaxLat = 85.0;

        public static double MercY(double lat)
        {
            lat = Math.Clamp(lat, -MaxLat, MaxLat);
            return Math.Log(Math.Tan(Math.PI / 4 + lat * Math.PI / 360.0)) * 180.0 / Math.PI;
        }

        public static double InvMercY(double y) => (2 * Math.Atan(Math.Exp(y * Math.PI / 180.0)) - Math.PI / 2) * 180.0 / Math.PI;

        public static Vector2 ToMap(GeoPoint p) => new Vector2((float)p.Lon, (float)MercY(p.Lat));
        public static Vector3 ToWorld(GeoPoint p) => new Vector3((float)p.Lon, (float)MercY(p.Lat), 0f);
        public static GeoPoint ToGeo(Vector2 m) => new GeoPoint(InvMercY(m.y), m.x);

        /// <summary>Сколько метров на местности в одной мировой единице на данной широте.</summary>
        public static double MetersPerUnit(double lat) => 2 * Math.PI * Geo.EarthRadiusM / 360.0 * Math.Cos(lat * Math.PI / 180.0);
    }
}
