using System;
using NavalCommand.Core;
using NavalCommand.Scenario;
using NavalCommand.Sim;
using NUnit.Framework;
using UnityEngine;

namespace NavalCommand.Tests
{
    public class SimulationTests
    {
        [Test]
        public void Ship_FollowsWaypoint()
        {
            var w = new SimWorld(DateTime.UtcNow, 1);
            var side = w.AddSide("A", Color.white, true);
            var start = new GeoPoint(70, 10);
            var ship = w.Add(new Unit(UnitDatabase.Frigate, side, "T", start, 0));
            var wp = Geo.Destination(start, 90, 20000);
            ship.Waypoints.Add(wp);
            for (int i = 0; i < 3600; i++) w.Step(1);
            Assert.That(ship.Waypoints, Is.Empty, "точка маршрута должна быть пройдена");
        }

        [Test]
        public void Radar_DetectsAircraft_AndRespectsHorizon()
        {
            var w = new SimWorld(DateTime.UtcNow, 2);
            var a = w.AddSide("A", Color.white, true);
            var b = w.AddSide("B", Color.red);
            a.SetRelation(b, Relation.Hostile);
            var ship = w.Add(new Unit(UnitDatabase.AawDestroyer, a, "S", new GeoPoint(70, 10), 0));
            ship.DesiredSpeedMps = ship.SpeedMps = 0;
            var near = w.Add(new Unit(UnitDatabase.Bomber, b, "N", Geo.Destination(ship.Position, 0, 200000), 0));
            var lowFar = w.Add(new Unit(UnitDatabase.Frigate, b, "F", Geo.Destination(ship.Position, 90, 120000), 0));
            near.DesiredSpeedMps = near.SpeedMps = lowFar.DesiredSpeedMps = lowFar.SpeedMps = 0;
            for (int i = 0; i < 20; i++) w.Step(1);
            Assert.That(a.Contacts.ContainsKey(near), "самолёт на 200 км должен быть обнаружен");
            Assert.That(!a.Contacts.TryGetValue(lowFar, out var c) || !c.RadarTrack, "корабль за радиогоризонтом РЛС не видит");
        }

        [Test]
        public void DemoScenario_RunsTwoHoursWithoutErrors()
        {
            var w = DemoScenario.Create();
            for (int i = 0; i < 14400 && w.Result == null; i++) w.Step(0.5);
            Assert.That(w.Units.Count, Is.GreaterThan(0));
        }
    }
}
