namespace NavalCommand.Core
{
    /// <summary>Единицы измерения. Внутри симуляции — только СИ (м, м/с, с).</summary>
    public static class Measure
    {
        public const double Knot = 1852.0 / 3600.0;
        public const double NauticalMile = 1852.0;

        public static double Kts(double knots) => knots * Knot;
        public static double ToKts(double mps) => mps / Knot;
        public static double Km(double km) => km * 1000.0;

        public static string Distance(double m) =>
            m >= 10000 ? $"{m / 1000:0} км" : m >= 1000 ? $"{m / 1000:0.0} км" : $"{m:0} м";
    }
}
