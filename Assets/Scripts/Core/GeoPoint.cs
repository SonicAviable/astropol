using System;

namespace NavalCommand.Core
{
    /// <summary>Точка на поверхности Земли, градусы WGS-84.</summary>
    [Serializable]
    public struct GeoPoint
    {
        public double Lat, Lon;

        public GeoPoint(double lat, double lon) { Lat = lat; Lon = lon; }

        public override string ToString() => Geo.FormatLatLon(this);
    }
}
