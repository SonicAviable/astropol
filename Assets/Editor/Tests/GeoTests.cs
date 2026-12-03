using NavalCommand.Core;
using NUnit.Framework;

namespace NavalCommand.Tests
{
    public class GeoTests
    {
        [Test]
        public void Distance_MoscowToSaintPetersburg()
        {
            double d = Geo.Distance(new GeoPoint(55.7558, 37.6173), new GeoPoint(59.9343, 30.3351));
            Assert.That(d / 1000.0, Is.EqualTo(634).Within(5));
        }

        [Test]
        public void Destination_ThenDistanceAndBearing_RoundTrip()
        {
            var a = new GeoPoint(69.5, 8.0);
            var b = Geo.Destination(a, 63.0, 250000);
            Assert.That(Geo.Distance(a, b), Is.EqualTo(250000).Within(1));
            Assert.That(Geo.Bearing(a, b), Is.EqualTo(63.0).Within(0.01));
        }

        [Test]
        public void Mercator_RoundTrip()
        {
            var p = new GeoPoint(71.25, -12.5);
            var q = MapProjection.ToGeo(MapProjection.ToMap(p));
            Assert.That(q.Lat, Is.EqualTo(p.Lat).Within(1e-4));
            Assert.That(q.Lon, Is.EqualTo(p.Lon).Within(1e-4));
        }

        [Test]
        public void RadarHorizon_ShipMastToSeaSkimmer()
        {
            Assert.That(Geo.RadarHorizonM(25, 0) / 1000.0, Is.EqualTo(20.6).Within(0.1));
        }

        [Test]
        public void Angles_Normalize()
        {
            Assert.That(Geo.DeltaAngle(350, 10), Is.EqualTo(20).Within(1e-9));
            Assert.That(Geo.DeltaAngle(10, 350), Is.EqualTo(-20).Within(1e-9));
            Assert.That(Geo.NormalizeLon(190), Is.EqualTo(-170).Within(1e-9));
            Assert.That(Geo.NormalizeLon(-190), Is.EqualTo(170).Within(1e-9));
        }
    }
}
