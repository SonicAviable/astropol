using System;

namespace NavalCommand.Core
{
    /// <summary>Сферическая геодезия: дальность, пеленг, прямая задача, радиогоризонт.</summary>
    public static class Geo
    {
        public const double EarthRadiusM = 6371008.8;
        const double D2R = Math.PI / 180.0, R2D = 180.0 / Math.PI;

        public static double Distance(GeoPoint a, GeoPoint b)
        {
            double p1 = a.Lat * D2R, p2 = b.Lat * D2R;
            double sdp = Math.Sin((p2 - p1) / 2), sdl = Math.Sin((b.Lon - a.Lon) * D2R / 2);
            double h = sdp * sdp + Math.Cos(p1) * Math.Cos(p2) * sdl * sdl;
            return 2 * EarthRadiusM * Math.Asin(Math.Min(1.0, Math.Sqrt(h)));
        }

        /// <summary>Начальный истинный пеленг из a на b, 0..360.</summary>
        public static double Bearing(GeoPoint a, GeoPoint b)
        {
            double p1 = a.Lat * D2R, p2 = b.Lat * D2R, dl = (b.Lon - a.Lon) * D2R;
            double y = Math.Sin(dl) * Math.Cos(p2);
            double x = Math.Cos(p1) * Math.Sin(p2) - Math.Sin(p1) * Math.Cos(p2) * Math.Cos(dl);
            return NormalizeDeg(Math.Atan2(y, x) * R2D);
        }

        public static GeoPoint Destination(GeoPoint a, double bearingDeg, double distM)
        {
            double d = distM / EarthRadiusM, b = bearingDeg * D2R, p1 = a.Lat * D2R, l1 = a.Lon * D2R;
            double p2 = Math.Asin(Math.Sin(p1) * Math.Cos(d) + Math.Cos(p1) * Math.Sin(d) * Math.Cos(b));
            double l2 = l1 + Math.Atan2(Math.Sin(b) * Math.Sin(d) * Math.Cos(p1), Math.Cos(d) - Math.Sin(p1) * Math.Sin(p2));
            return new GeoPoint(p2 * R2D, NormalizeLon(l2 * R2D));
        }

        /// <summary>Линейная смесь координат — только для близких точек (сглаживание трасс).</summary>
        public static GeoPoint Lerp(GeoPoint a, GeoPoint b, double t) =>
            new GeoPoint(a.Lat + (b.Lat - a.Lat) * t, NormalizeLon(a.Lon + DeltaAngle(a.Lon, b.Lon) * t));

        public static double NormalizeDeg(double d) { d %= 360.0; return d < 0 ? d + 360.0 : d; }
        public static double NormalizeLon(double lon) { lon = (lon + 180.0) % 360.0; return lon < 0 ? lon + 180.0 : lon - 180.0; }

        /// <summary>Кратчайший поворот от from к to, -180..180.</summary>
        public static double DeltaAngle(double from, double to)
        {
            double d = NormalizeDeg(to - from);
            return d > 180.0 ? d - 360.0 : d;
        }

        /// <summary>Дальность радиогоризонта (стандартная рефракция, 4/3 радиуса Земли). Высоты в метрах.</summary>
        public static double RadarHorizonM(double h1, double h2) =>
            4120.0 * (Math.Sqrt(Math.Max(0, h1)) + Math.Sqrt(Math.Max(0, h2)));

        public static string FormatLatLon(GeoPoint p) => $"{Dms(p.Lat, 'С', 'Ю', 2)}  {Dms(p.Lon, 'В', 'З', 3)}";

        static string Dms(double v, char pos, char neg, int degDigits)
        {
            char h = v >= 0 ? pos : neg;
            v = Math.Abs(v);
            int d = (int)v;
            double mf = (v - d) * 60;
            int m = (int)mf;
            int s = (int)Math.Round((mf - m) * 60);
            if (s == 60) { s = 0; m++; }
            if (m == 60) { m = 0; d++; }
            return $"{d.ToString(new string('0', degDigits))}°{m:00}'{s:00}\"{h}";
        }
    }
}
