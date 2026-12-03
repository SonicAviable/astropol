using System;
using NavalCommand.Core;

namespace NavalCommand.Sim
{
    /// <summary>Применение оружия: автоматическое по доктрине огня, ручное по команде, поражение целей, тактика авиации.</summary>
    public static class CombatSystem
    {
        internal static void Step(SimWorld w, double dt)
        {
            int n = w.Units.Count; // пуски добавляют юниты в конец — их не обходим в этом шаге
            for (int i = 0; i < n; i++)
            {
                var u = w.Units[i];
                if (!u.IsAlive) continue;
                if (u is Missile m) { Impact(w, m, dt); continue; }

                foreach (var mt in u.Mounts)
                    if (mt.Cooldown > 0f) mt.Cooldown -= (float)dt;
                if ((u.AiTimer -= dt) > 0) continue;
                u.AiTimer = 1.0;
                AirTactics(w, u);
                AutoEngage(w, u);
            }
        }

        /// <summary>Ручная атака контакта. Самолёт вне дальности выходит на перехват.</summary>
        public static bool ManualAttack(SimWorld w, Unit u, Contact c)
        {
            foreach (var mt in u.Mounts)
            {
                if (mt.Rounds <= 0 || mt.Weapon.IsGun || !Engageable(w, u, mt.Weapon, c, out _)) continue;
                Fire(w, u, mt, c);
                return true;
            }
            if (u.Domain != Domain.Air || !HasWeaponFor(u, c)) return false;
            u.InterceptContact = c;
            u.DesiredSpeedMps = u.MaxSpeedMps * 0.85;
            w.Notify(u.Side, Severity.Info, $"«{u.Name}»: выход на рубеж пуска по {c.DisplayName}.");
            return true;
        }

        static void Impact(SimWorld w, Missile m, double dt)
        {
            if (m.Travelled > m.Weapon.RangeM * 1.25) { m.Removed = true; return; } // самоликвидация
            var t = m.Target;
            if (!m.Acquired || t == null || !t.IsAlive) return;

            double horiz = Geo.Distance(m.Position, t.Position), dz = m.AltM - t.AltM;
            if (Math.Sqrt(horiz * horiz + dz * dz) > (m.SpeedMps + t.SpeedMps) * dt + 60) return;

            m.Removed = true;
            bool hit = w.Rng.NextDouble() < m.Weapon.Pk;
            if (!m.Weapon.IsGun || hit) w.RaiseDetonation(t.Position, hit, m, t);
            if (!hit)
            {
                if (!m.Weapon.IsGun && t.Domain != Domain.Missile)
                    w.Notify(m.Side, Severity.Combat, $"{m.Weapon.ShortName}: промах по {SimWorld.NameFor(m.Side, t)}.");
                return;
            }
            t.Hp -= m.Weapon.Damage;
            if (t.Hp <= 0f) { w.Destroy(t, m); return; }
            w.Notify(t.Side, Severity.Loss, $"Попадание в «{t.Name}»: {m.Weapon.ShortName}. Боеспособность {t.HealthFraction * 100:0}%.");
            w.Notify(m.Side, Severity.Kill, $"Попадание: {SimWorld.NameFor(m.Side, t)} поражена ({m.Weapon.ShortName}).");
        }

        static void AutoEngage(SimWorld w, Unit u)
        {
            foreach (var mt in u.Mounts)
            {
                if (mt.Rounds <= 0 || mt.Cooldown > 0f) continue;
                Contact best = null;
                double bestScore = double.MaxValue;
                foreach (var c in u.Side.Contacts.Values)
                {
                    if (!Permitted(u.Side, c) || !Engageable(w, u, mt.Weapon, c, out double d)) continue;
                    double score = c.Target.Domain == Domain.Missile ? d * 0.3 : d; // ракеты — в первую очередь
                    if (score < bestScore) { bestScore = score; best = c; }
                }
                if (best != null) Fire(w, u, mt, best);
            }
        }

        static bool Engageable(SimWorld w, Unit u, WeaponDef wd, Contact c, out double d)
        {
            d = 0;
            if (c.Lost || !c.DomainKnown || !c.Target.IsAlive) return false;
            if ((wd.Targets & c.Target.Domain.Mask()) == 0) return false;
            if (c.ErrorM > Math.Max(wd.SeekerRangeM * 0.5, 1500)) return false; // нужна точность целеуказания
            d = Geo.Distance(u.Position, c.Position);
            if (d > wd.RangeM * 0.95) return false;
            return w.CountInbound(u.Side, c.Target) < wd.MaxPerTarget;
        }

        /// <summary>Доктрина огня. Самооборона от опознанных ракет разрешена всегда.</summary>
        static bool Permitted(Side side, Contact c)
        {
            if (c.Identified && c.Relation == Relation.Hostile && c.Target.Domain == Domain.Missile) return true;
            return side.Wcs switch
            {
                WeaponControl.Free => c.Relation == Relation.Hostile || !c.Identified,
                WeaponControl.Tight => c.Identified && c.Relation == Relation.Hostile,
                _ => false
            };
        }

        static void Fire(SimWorld w, Unit u, WeaponMount mt, Contact c)
        {
            var wd = mt.Weapon;
            int count = Math.Min(Math.Min(wd.Salvo, mt.Rounds), Math.Max(1, wd.MaxPerTarget - w.CountInbound(u.Side, c.Target)));
            for (int i = 0; i < count; i++) w.Add(new Missile(wd, u, c));
            mt.Rounds -= count;
            mt.Cooldown = wd.ReloadSec;
            if (!wd.IsGun)
                w.Notify(u.Side, Severity.Combat, $"«{u.Name}»: пуск {count}× {wd.ShortName} по {c.DisplayName}, дальность {Measure.Distance(Geo.Distance(u.Position, c.Position))}.");
        }

        static bool HasWeaponFor(Unit u, Contact c)
        {
            if (!c.DomainKnown) return false;
            foreach (var mt in u.Mounts)
                if (mt.Rounds > 0 && !mt.Weapon.IsGun && (mt.Weapon.Targets & c.Target.Domain.Mask()) != 0) return true;
            return false;
        }

        static void AirTactics(SimWorld w, Unit u)
        {
            if (u.Domain != Domain.Air) return;

            var ic = u.InterceptContact;
            if (ic != null && (ic.Lost || !ic.Target.IsAlive || !HasWeaponFor(u, ic)))
            {
                u.InterceptContact = null;
                u.DesiredSpeedMps = Measure.Kts(u.Class.CruiseSpeedKts);
            }

            // Автоперехват воздушных целей (если игрок недавно не отдавал команд).
            if (u.InterceptContact == null && !u.Rtb && u.Side.Wcs != WeaponControl.Hold && w.Time >= u.AiSuppressedUntil)
            {
                WeaponDef aa = null;
                foreach (var mt in u.Mounts)
                    if (mt.Rounds > 0 && (mt.Weapon.Targets & TargetMask.Air) != 0) { aa = mt.Weapon; break; }
                if (aa != null)
                {
                    Contact best = null;
                    double bestD = aa.RangeM * 2.5;
                    foreach (var c in u.Side.Contacts.Values)
                    {
                        if (c.Lost || !c.Identified || c.Relation != Relation.Hostile || c.Target.Domain != Domain.Air || !c.Target.IsAlive) continue;
                        double d = Geo.Distance(u.Position, c.Position);
                        if (d < bestD) { bestD = d; best = c; }
                    }
                    if (best != null)
                    {
                        u.InterceptContact = best;
                        u.DesiredSpeedMps = u.MaxSpeedMps * 0.85;
                        w.Notify(u.Side, Severity.Combat, $"«{u.Name}»: перехват {best.DisplayName}.");
                    }
                }
            }

            // Боекомплект израсходован — возврат на базу.
            if (!u.Rtb && u.Home.HasValue && u.Mounts.Length > 0 && AllExpended(u))
            {
                u.Rtb = true;
                u.InterceptContact = null;
                u.LoopWaypoints = false;
                u.Waypoints.Clear();
                u.Waypoints.Add(u.Home.Value);
                u.DesiredSpeedMps = Measure.Kts(u.Class.CruiseSpeedKts);
                w.Notify(u.Side, Severity.Info, $"«{u.Name}»: боекомплект израсходован, возвращается на базу.");
            }
        }

        static bool AllExpended(Unit u)
        {
            foreach (var mt in u.Mounts)
                if (mt.Rounds > 0) return false;
            return true;
        }
    }
}
