using System;
using System.Collections.Generic;
using NavalCommand.Core;

namespace NavalCommand.Sim
{
    public sealed class WeaponMount
    {
        public readonly MountDef Def;
        public int Rounds;
        public float Cooldown;
        public WeaponMount(MountDef def) { Def = def; Rounds = def.Rounds; }
        public WeaponDef Weapon => Def.Weapon;
    }

    public sealed class SensorState
    {
        public readonly SensorDef Def;
        public float Timer;
        public SensorState(SensorDef def, float phase) { Def = def; Timer = phase; }
    }

    /// <summary>Платформа на карте: корабль, самолёт, ракета.</summary>
    public class Unit
    {
        static int nextId;

        public Unit(UnitClass cls, Side side, string name, GeoPoint position, double headingDeg)
        {
            Id = ++nextId;
            Class = cls;
            Side = side;
            Name = name;
            Position = position;
            HeadingDeg = DesiredHeadingDeg = headingDeg;
            AltM = DesiredAltM = cls.DefaultAltM;
            SpeedMps = DesiredSpeedMps = Measure.Kts(cls.CruiseSpeedKts);
            Hp = cls.MaxHp;
            Mounts = new WeaponMount[cls.Mounts.Length];
            for (int i = 0; i < Mounts.Length; i++) Mounts[i] = new WeaponMount(cls.Mounts[i]);
            Sensors = new SensorState[cls.Sensors.Length];
            for (int i = 0; i < Sensors.Length; i++) Sensors[i] = new SensorState(cls.Sensors[i], (Id * 0.37f + i) % cls.Sensors[i].SweepSec);
        }

        public int Id { get; }
        public string Name;
        public UnitClass Class { get; }
        public Side Side { get; }

        public GeoPoint Position;
        public double AltM, DesiredAltM, HeadingDeg, DesiredHeadingDeg, SpeedMps, DesiredSpeedMps;
        public readonly List<GeoPoint> Waypoints = new();
        public bool LoopWaypoints;

        public float Hp;
        public bool Removed;
        public bool IsAlive => !Removed && Hp > 0f;

        public bool RadarActive = true;
        public GeoPoint? Home;
        public bool Rtb;
        public Contact InterceptContact;
        public double AiTimer, AiSuppressedUntil;

        public readonly WeaponMount[] Mounts;
        public readonly SensorState[] Sensors;

        public Domain Domain => Class.Domain;
        public float HealthFraction => Class.MaxHp > 0 ? Math.Clamp(Hp / Class.MaxHp, 0f, 1f) : 0f;

        /// <summary>Повреждённый корабль теряет ход.</summary>
        public double MaxSpeedMps => Measure.Kts(Class.MaxSpeedKts) * (Domain == Domain.Surface ? Math.Max(0.25, HealthFraction) : 1.0);

        public SensorDef PrimaryRadar
        {
            get
            {
                SensorDef best = null;
                foreach (var s in Sensors)
                    if (s.Def.Kind == SensorKind.Radar && (best == null || s.Def.RangeM > best.RangeM)) best = s.Def;
                return best;
            }
        }

        public bool IsEmitting => RadarActive && PrimaryRadar != null;

        public void SetCourse(GeoPoint p, bool append)
        {
            if (!append) { Waypoints.Clear(); LoopWaypoints = false; }
            InterceptContact = null;
            Rtb = false;
            Waypoints.Add(p);
        }
    }

    /// <summary>Ракета или снаряд в полёте. Наводится по данным стороны, на конечном участке — ГСН.</summary>
    public sealed class Missile : Unit
    {
        public Missile(WeaponDef weapon, Unit launcher, Contact guidance)
            : base(UnitDatabase.MissileClass(weapon), launcher.Side, weapon.ShortName, launcher.Position, Geo.Bearing(launcher.Position, guidance.Position))
        {
            Weapon = weapon;
            Launcher = launcher;
            Guidance = guidance;
            Target = guidance.Target;
            AimPoint = guidance.Position;
            RadarActive = false;
            AltM = launcher.AltM + (launcher.Domain == Domain.Surface ? 15 : 0);
            DesiredAltM = IsAirTarget(Target) ? guidance.AltM : weapon.CruiseAltM;
            Acquired = weapon.IsGun;
        }

        public readonly WeaponDef Weapon;
        public readonly Unit Launcher;
        public Contact Guidance;
        public Unit Target;
        public GeoPoint AimPoint;
        public bool Acquired;
        public double Travelled;

        public static bool IsAirTarget(Unit u) => u != null && (u.Domain == Domain.Air || u.Domain == Domain.Missile);
    }
}
