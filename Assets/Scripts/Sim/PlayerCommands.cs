using System.Collections.Generic;
using NavalCommand.Core;

namespace NavalCommand.Sim
{
    /// <summary>Команды игрока — единая точка для горячих клавиш и кнопок интерфейса.</summary>
    public static class PlayerCommands
    {
        const double AiSuppressSec = 180;

        public static void MoveTo(SimWorld w, IReadOnlyList<Unit> units, GeoPoint p, bool append)
        {
            foreach (var u in units)
            {
                if (u is Missile) continue;
                u.SetCourse(p, append);
                u.AiSuppressedUntil = w.Time + AiSuppressSec;
            }
        }

        public static void Attack(SimWorld w, IReadOnlyList<Unit> units, Contact c)
        {
            int ok = 0;
            foreach (var u in units)
                if (!(u is Missile) && CombatSystem.ManualAttack(w, u, c)) { ok++; u.AiSuppressedUntil = w.Time + AiSuppressSec; }
            if (ok == 0) w.Notify(w.Player, Severity.Warning, $"Атака {c.DisplayName} невозможна: нет подходящего оружия, цель вне дальности или неточное целеуказание.");
        }

        public static void ClearRoute(IReadOnlyList<Unit> units)
        {
            foreach (var u in units)
            {
                u.Waypoints.Clear();
                u.LoopWaypoints = false;
                u.InterceptContact = null;
            }
        }

        public static void ToggleRadar(SimWorld w, IReadOnlyList<Unit> units)
        {
            if (units.Count == 0) return;
            bool on = !units[0].RadarActive;
            foreach (var u in units) u.RadarActive = on;
            w.Notify(w.Player, Severity.Info, on
                ? $"РЛС включены ({units.Count} ед.). Излучение засекается СРТР противника."
                : $"Режим радиомолчания ({units.Count} ед.). Обстановка — только по данным других средств.");
        }

        public static void SetThrottle(IReadOnlyList<Unit> units, Throttle t)
        {
            foreach (var u in units)
            {
                double cruise = Measure.Kts(u.Class.CruiseSpeedKts);
                u.DesiredSpeedMps = t switch
                {
                    Throttle.Stop => u.Domain == Domain.Air ? cruise * 0.7 : 0,
                    Throttle.Cruise => cruise,
                    _ => u.MaxSpeedMps
                };
            }
        }

        public static void CycleWcs(SimWorld w)
        {
            var s = w.Player;
            s.Wcs = s.Wcs == WeaponControl.Free ? WeaponControl.Hold : s.Wcs + 1;
            w.Notify(s, Severity.Warning, $"Режим огня: {s.Wcs.Ru()}.");
        }
    }
}
