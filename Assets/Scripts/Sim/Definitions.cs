using System;

namespace NavalCommand.Sim
{
    public sealed class SensorDef
    {
        public string Name;
        public SensorKind Kind;
        public double RangeM;          // дальность обнаружения цели с ЭПР 1 м²
        public double MaxRangeM;       // инструментальная дальность (0 — 1.5 × RangeM)
        public TargetMask Targets;
        public float SweepSec = 4f;    // период обзора
        public double MastHeightM;     // высота антенны

        public double Instrumented => MaxRangeM > 0 ? MaxRangeM : RangeM * 1.5;
    }

    public sealed class WeaponDef
    {
        public string Name, ShortName, Seeker;
        public TargetMask Targets;
        public double RangeM, SpeedMps, SeekerRangeM;
        public double CruiseAltM, TerminalAltM, TerminalRangeM; // профиль полёта по надводной цели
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
        public string Name;       // полное наименование класса
        public string ShortName;  // как называет опознанную цель оператор
        public string TypeName;   // тип (после классификации)
        public string Nation;
        public Domain Domain;
        public double MaxSpeedKts, CruiseSpeedKts, DefaultAltM, Rcs = 1; // ЭПР, м²
        public float TurnRateDeg = 3f, AccelMps2 = 0.2f, ClimbMps, MaxHp = 100f;
        public int ScoreValue = 10;
        public bool Detectable = true;
        public SensorDef[] Sensors = Array.Empty<SensorDef>();
        public MountDef[] Mounts = Array.Empty<MountDef>();
    }
}
