using System;
using System.Collections.Generic;
using NavalCommand.Core;

namespace NavalCommand.Sim
{
    /// <summary>
    /// Обнаружение: РЛС (дальность ∝ ЭПР^¼, радиогоризонт, вероятность за обзор) и СРТР (пеленг на излучающие РЛС).
    /// Контакты общие для стороны — модель обмена данными по линиям связи.
    /// </summary>
    static class SensorSystem
    {
        static readonly List<Unit> drop = new();

        public static void Step(SimWorld w, double dt)
        {
            foreach (var u in w.Units)
            {
                if (!u.IsAlive) continue;
                foreach (var s in u.Sensors)
                {
                    s.Timer -= (float)dt;
                    if (s.Timer > 0f) continue;
                    s.Timer = s.Def.SweepSec;
                    if (s.Def.Kind == SensorKind.Radar) { if (u.RadarActive) RadarSweep(w, u, s.Def); }
                    else EsmSweep(w, u, s.Def);
                }
            }
            foreach (var side in w.Sides) Age(w, side, dt);
        }

        static void RadarSweep(SimWorld w, Unit obs, SensorDef s)
        {
            double h = obs.AltM + s.MastHeightM;
            foreach (var t in w.Units)
            {
                if (!t.IsAlive || t.Side == obs.Side || !t.Class.Detectable) continue;
                if ((s.Targets & t.Domain.Mask()) == 0) continue;
                double d = Geo.Distance(obs.Position, t.Position);
                double range = Math.Min(s.RangeM * Math.Pow(Math.Max(t.Class.Rcs, 0.0001), 0.25), s.Instrumented); // R ∝ ЭПР^¼
                if (d > range || d > Geo.RadarHorizonM(h, t.AltM)) continue;
                if (w.Rng.NextDouble() > 0.92) continue;
                RadarDetect(w, obs, t, d);
            }
        }

        static void RadarDetect(SimWorld w, Unit obs, Unit t, double d)
        {
            var side = obs.Side;
            bool isNew = !side.Contacts.TryGetValue(t, out var c);
            if (isNew) { c = new Contact(t, side, w.Time); side.Contacts[t] = c; }
            bool wasLost = c.Lost;

            double err = 50 + d * 0.003;
            var measured = Geo.Destination(t.Position, w.Rng.NextDouble() * 360, err * w.Rng.NextDouble());
            bool tracking = c.RadarTrack && !wasLost;
            c.Position = tracking ? Geo.Lerp(c.Position, measured, 0.35) : measured; // сглаживание трассы
            c.ErrorM = err;
            c.AltM = t.AltM;
            c.CourseDeg = t.HeadingDeg;
            c.SpeedMps = t.SpeedMps;
            if (!c.RadarTrack) { c.RadarTrack = true; c.TrackStart = w.Time; }
            c.LastSeen = c.LastRadar = w.Time;
            c.Lost = false;
            c.DomainKnown = true;

            if (!c.Classified && w.Time - c.TrackStart >= ClassifyTime(t.Domain))
            {
                c.Classified = c.Identified = true;
                c.Relation = side.RelationTo(t.Side);
                c.ClassGuess = t.Domain == Domain.Missile ? null : t.Class.TypeName;
                if (t.Domain != Domain.Missile)
                    w.Notify(side, Severity.Contact, $"Классифицирован: {c.DisplayName} — {c.Relation.Ru()}.");
            }
            if (c.Classified && !c.ClassKnown && t.Domain != Domain.Missile && w.Time - c.TrackStart >= ClassifyTime(t.Domain) * 3)
            {
                c.ClassKnown = true; // опознан класс (сигнатура, ИК/оптика, разведданные)
                c.ClassGuess = t.Class.ShortName;
                w.Notify(side, Severity.Contact, $"Опознан: {c.DisplayName}.");
            }

            string where = $"пеленг {Geo.Bearing(obs.Position, t.Position):000}°, {Measure.Distance(d)} от «{obs.Name}»";
            if (t.Domain == Domain.Missile)
            {
                if (isNew && w.Time - side.LastMissileAlert > 20)
                {
                    side.LastMissileAlert = w.Time;
                    w.Notify(side, Severity.Warning, $"ВНИМАНИЕ! Ракеты в воздухе: {where}.");
                }
            }
            else if (isNew || wasLost)
                w.Notify(side, Severity.Contact, $"{(isNew ? "Новый контакт" : "Контакт восстановлен")}: {c.DisplayName}, {where}.");
        }

        static double ClassifyTime(Domain d) => d switch { Domain.Missile => 2, Domain.Air => 25, _ => 60 };

        static void EsmSweep(SimWorld w, Unit obs, SensorDef s)
        {
            double h = obs.AltM + s.MastHeightM;
            foreach (var t in w.Units)
            {
                if (!t.IsAlive || t.Side == obs.Side || !t.IsEmitting) continue;
                var radar = t.PrimaryRadar;
                double d = Geo.Distance(obs.Position, t.Position);
                if (d > s.RangeM || d > radar.Instrumented * 1.3 || d > Geo.RadarHorizonM(h, t.AltM + radar.MastHeightM)) continue;
                EsmDetect(w, obs, t, radar, d);
            }
        }

        static void EsmDetect(SimWorld w, Unit obs, Unit t, SensorDef radar, double d)
        {
            var side = obs.Side;
            bool isNew = !side.Contacts.TryGetValue(t, out var c);
            if (isNew) { c = new Contact(t, side, w.Time); side.Contacts[t] = c; }
            bool wasLost = c.Lost;

            if (!c.Identified)
            {
                // Сигнатура излучения из библиотеки — принадлежность и тип РЛС известны, место — нет.
                c.Identified = true;
                c.Relation = side.RelationTo(t.Side);
                c.ClassGuess = radar.Name;
            }
            c.Lost = false;
            c.LastSeen = w.Time;
            c.DomainKnown = true;
            if (c.RadarTrack) return; // точная радиолокационная трасса уже есть

            double err = Math.Max(8000, d * 0.12);
            if (isNew || wasLost || c.ErrorM > err)
            {
                c.Position = Geo.Destination(t.Position, w.Rng.NextDouble() * 360, err * 0.6 * w.Rng.NextDouble());
                c.ErrorM = err;
            }
            c.AltM = t.AltM;
            c.SpeedMps = 0;
            if (isNew || wasLost)
                w.Notify(side, Severity.Contact, $"Радиоперехват: {c.DisplayName}, пеленг {Geo.Bearing(obs.Position, t.Position):000}° (СРТР «{obs.Name}»).");
        }

        /// <summary>Счисление пути, рост ошибки, потеря и забывание контактов.</summary>
        static void Age(SimWorld w, Side side, double dt)
        {
            drop.Clear();
            foreach (var c in side.Contacts.Values)
            {
                double age = w.Time - c.LastSeen;
                if (c.RadarTrack && w.Time - c.LastRadar > 25) c.RadarTrack = false;
                if (!c.Lost && c.SpeedMps > 0) c.Position = Geo.Destination(c.Position, c.CourseDeg, c.SpeedMps * dt);
                if (age > 12) c.ErrorM += c.SpeedMps * 0.25 * dt;

                double lostAfter = c.Target.Domain switch { Domain.Missile => 15, Domain.Air => 120, _ => 600 };
                if (!c.Lost && age > lostAfter)
                {
                    c.Lost = true;
                    if (c.Target.Domain != Domain.Missile) w.Notify(side, Severity.Contact, $"Контакт потерян: {c.DisplayName}.");
                }
                if (age > lostAfter * 3) drop.Add(c.Target);
            }
            foreach (var t in drop) side.Contacts.Remove(t);
        }
    }
}
