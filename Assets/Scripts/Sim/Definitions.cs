using System;

namespace NavalCommand.Sim
{
    public sealed class SensorDef
    {
        public string Name;
        public SensorKind Kind;
        public double RangeM;          // номинальная дальность по цели с ЭПР 1
        public TargetMask Targets;
        public float SweepSec = 4f;    // период обзора
        public double MastHeightM;     // высота антенны над палубой / ВПП
    }

    public sealed class WeaponDef
    {
        public string Name, ShortName;
        public TargetMask Targets;
        public double RangeM, SpeedMps, CruiseAltM, SeekerRangeM;
        public float Pk, Damage, ReloadSec = 3f, TurnRateDeg = 25f;
        public int Salvo = 1, MaxPerTarget = 2;
        public double Rcs = 0.05;
        public bool IsGun;
    }

    public sealed class MountDef
    {
        public readonly WeaponDef Weapon;
        public readonly int Rounds;
        public MountDef(WeaponDef weapon, int rounds) { Weapon = weapon; Rounds = rounds; }
    }

    public sealed class UnitClass
    {
        public string Name, TypeName;
        public Domain Domain;
        public double MaxSpeedKts, CruiseSpeedKts, DefaultAltM, Rcs = 1;
        public float TurnRateDeg = 3f, AccelMps2 = 0.2f, ClimbMps, MaxHp = 100f;
        public int ScoreValue = 10;
        public bool Detectable = true;
        public SensorDef[] Sensors = Array.Empty<SensorDef>();
        public MountDef[] Mounts = Array.Empty<MountDef>();
    }
}
