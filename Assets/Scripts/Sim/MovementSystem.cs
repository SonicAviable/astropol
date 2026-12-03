using System;
using NavalCommand.Core;

namespace NavalCommand.Sim
{
    /// <summary>Навигация по маршруту, наведение ракет и интегрирование движения по большому кругу.</summary>
    static class MovementSystem
    {
        public static void Step(SimWorld w, double dt)
        {
            foreach (var u in w.Units)
            {
                if (!u.IsAlive) continue;
                if (u is Missile m) Guide(w, m);
                else Navigate(w, u, dt);
                Integrate(u, dt);
            }
        }

        static void Navigate(SimWorld w, Unit u, double dt)
        {
            if (u.InterceptContact != null)
            {
                u.DesiredHeadingDeg = Geo.Bearing(u.Position, u.InterceptContact.Position);
                return;
            }

            for (int guard = 0; guard < 4 && u.Waypoints.Count > 0; guard++)
            {
                var wp = u.Waypoints[0];
                double arrive = Math.Max(u.SpeedMps * dt * 2, u.Domain == Domain.Air ? 2500 : 400);
                if (Geo.Distance(u.Position, wp) > arrive)
                {
                    u.DesiredHeadingDeg = Geo.Bearing(u.Position, wp);
                    return;
                }
                u.Waypoints.RemoveAt(0);
                if (u.LoopWaypoints) u.Waypoints.Add(wp);
            }

            if (u.Waypoints.Count > 0 && !u.LoopWaypoints) return;
            if (u.Rtb && u.Waypoints.Count == 0)
            {
                u.Removed = true; // посадка
                w.Notify(u.Side, Severity.Info, $"«{u.Name}» произвёл посадку на аэродроме.");
                return;
            }
            // Без маршрута самолёт барражирует, корабль держит курс.
            if (u.Domain == Domain.Air)
                u.DesiredHeadingDeg = Geo.NormalizeDeg(u.HeadingDeg + u.Class.TurnRateDeg * 0.5);
        }

        static void Guide(SimWorld w, Missile m)
        {
            var wd = m.Weapon;
            if (m.Target != null && !m.Target.IsAlive) { m.Target = null; m.Acquired = false; }

            if (!m.Acquired)
            {
                var g = m.Guidance;
                if (g != null && !g.Lost && g.Target.IsAlive)
                {
                    m.AimPoint = g.Position; // целеуказание по линии связи
                    m.DesiredAltM = Missile.IsAirTarget(g.Target) ? g.AltM : ProfileAlt(wd, Geo.Distance(m.Position, g.Position));
                }
                double dAim = Geo.Distance(m.Position, m.AimPoint);
                if (dAim <= wd.SeekerRangeM) TryAcquire(w, m);
                if (!m.Acquired && dAim < 300) m.Guidance = null; // точка достигнута — дальше по инерции
            }

            if (m.Acquired)
            {
                var t = m.Target;
                double tgo = Geo.Distance(m.Position, t.Position) / Math.Max(1, m.SpeedMps);
                var lead = Geo.Destination(t.Position, t.HeadingDeg, t.SpeedMps * Math.Min(tgo, 30));
                m.DesiredHeadingDeg = Geo.Bearing(m.Position, lead);
                m.DesiredAltM = Missile.IsAirTarget(t) ? t.AltM : ProfileAlt(wd, Geo.Distance(m.Position, t.Position));
            }
            else if (m.Guidance != null || Geo.Distance(m.Position, m.AimPoint) > 300)
                m.DesiredHeadingDeg = Geo.Bearing(m.Position, m.AimPoint);
        }

        /// <summary>Профиль «высоко — низко»: марш на CruiseAlt, на конечном участке — снижение.</summary>
        static double ProfileAlt(WeaponDef wd, double distToTarget) =>
            wd.TerminalRangeM > 0 && distToTarget <= wd.TerminalRangeM ? wd.TerminalAltM : wd.CruiseAltM;

        /// <summary>Захват ГСН: ближайшая подходящая цель в секторе ±50°, приоритет — назначенной.</summary>
        static void TryAcquire(SimWorld w, Missile m)
        {
            Unit best = null;
            double bestD = double.MaxValue;
            foreach (var u in w.Units)
            {
                if (!u.IsAlive || u.Side == m.Side || !u.Class.Detectable) continue;
                if ((m.Weapon.Targets & u.Domain.Mask()) == 0) continue;
                if (m.Side.RelationTo(u.Side) == Relation.Friendly) continue;
                double d = Geo.Distance(m.Position, u.Position);
                if (d > m.Weapon.SeekerRangeM) continue;
                if (Math.Abs(Geo.DeltaAngle(m.HeadingDeg, Geo.Bearing(m.Position, u.Position))) > 50) continue;
                if (u == m.Target) d *= 0.3;
                if (d < bestD) { bestD = d; best = u; }
            }
            if (best == null) return;
            m.Target = best;
            m.Acquired = true;
        }

        static void Integrate(Unit u, double dt)
        {
            double turn = Geo.DeltaAngle(u.HeadingDeg, u.DesiredHeadingDeg);
            double maxTurn = u.Class.TurnRateDeg * dt;
            u.HeadingDeg = Geo.NormalizeDeg(u.HeadingDeg + Math.Clamp(turn, -maxTurn, maxTurn));

            double maxDv = u.Class.AccelMps2 * dt;
            u.SpeedMps += Math.Clamp(Math.Min(u.DesiredSpeedMps, u.MaxSpeedMps) - u.SpeedMps, -maxDv, maxDv);

            double climb = u.Class.ClimbMps * dt;
            u.AltM += Math.Clamp(u.DesiredAltM - u.AltM, -climb, climb);

            double step = u.SpeedMps * dt;
            if (step <= 0) return;
            u.Position = Geo.Destination(u.Position, u.HeadingDeg, step);
            if (u is Missile m) m.Travelled += step;
        }
    }
}
