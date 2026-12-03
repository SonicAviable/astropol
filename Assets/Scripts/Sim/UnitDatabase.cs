using System.Collections.Generic;
using NavalCommand.Core;

namespace NavalCommand.Sim
{
    /// <summary>
    /// База реальных платформ и вооружения. ТТХ — по открытым источникам, округлены;
    /// ЭПР — оценочные. Значения подобраны для правдоподобного боя, а не как справочные данные.
    /// </summary>
    public static class UnitDatabase
    {
        const TargetMask AirMsl = TargetMask.Air | TargetMask.Missile;
        const TargetMask All = TargetMask.Air | TargetMask.Missile | TargetMask.Surface;

        // ================= ДАТЧИКИ =================
        public static readonly SensorDef Spy1D = new() { Name = "AN/SPY-1D(V)", Kind = SensorKind.Radar, RangeM = Measure.Km(200), MaxRangeM = Measure.Km(370), Targets = All, SweepSec = 1f, MastHeightM = 22 };
        public static readonly SensorDef Spy1F = new() { Name = "AN/SPY-1F", Kind = SensorKind.Radar, RangeM = Measure.Km(120), MaxRangeM = Measure.Km(250), Targets = All, SweepSec = 1f, MastHeightM = 20 };
        public static readonly SensorDef Apy2 = new() { Name = "AN/APY-2", Kind = SensorKind.Radar, RangeM = Measure.Km(300), MaxRangeM = Measure.Km(520), Targets = All, SweepSec = 10f };
        public static readonly SensorDef Apg81 = new() { Name = "AN/APG-81", Kind = SensorKind.Radar, RangeM = Measure.Km(150), MaxRangeM = Measure.Km(220), Targets = All, SweepSec = 2f };
        public static readonly SensorDef Slq32 = new() { Name = "AN/SLQ-32(V)3", Kind = SensorKind.Esm, RangeM = Measure.Km(550), Targets = All, SweepSec = 5f, MastHeightM = 25 };
        public static readonly SensorDef NansenEsm = new() { Name = "Корабельная СРТР", Kind = SensorKind.Esm, RangeM = Measure.Km(450), Targets = All, SweepSec = 5f, MastHeightM = 22 };
        public static readonly SensorDef Ayr1 = new() { Name = "AN/AYR-1 ESM", Kind = SensorKind.Esm, RangeM = Measure.Km(650), Targets = All, SweepSec = 5f };

        public static readonly SensorDef FregatMA = new() { Name = "МР-710 «Фрегат-МА»", Kind = SensorKind.Radar, RangeM = Measure.Km(150), MaxRangeM = Measure.Km(300), Targets = All, SweepSec = 3f, MastHeightM = 35 };
        public static readonly SensorDef FregatMA2 = new() { Name = "МР-760 «Фрегат-МА»", Kind = SensorKind.Radar, RangeM = Measure.Km(140), MaxRangeM = Measure.Km(280), Targets = All, SweepSec = 3f, MastHeightM = 30 };
        public static readonly SensorDef ShipEsmRu = new() { Name = "Корабельная СРТР", Kind = SensorKind.Esm, RangeM = Measure.Km(500), Targets = All, SweepSec = 5f, MastHeightM = 30 };
        public static readonly SensorDef PnaD = new() { Name = "РЛС ПНА-Д", Kind = SensorKind.Radar, RangeM = Measure.Km(70), MaxRangeM = Measure.Km(450), Targets = TargetMask.Surface, SweepSec = 6f };
        public static readonly SensorDef N001K = new() { Name = "РЛС Н001К", Kind = SensorKind.Radar, RangeM = Measure.Km(80), MaxRangeM = Measure.Km(150), Targets = AirMsl, SweepSec = 2f };
        public static readonly SensorDef AirEsmRu = new() { Name = "Бортовая СРТР", Kind = SensorKind.Esm, RangeM = Measure.Km(550), Targets = All, SweepSec = 5f };

        // ================= ВООРУЖЕНИЕ =================
        public static readonly WeaponDef Sm2 = new() { Name = "RIM-66M SM-2MR Block IIIA", ShortName = "SM-2MR", Seeker = "полуактивная РЛ", Targets = AirMsl, RangeM = Measure.Km(167), SpeedMps = 1190, SeekerRangeM = Measure.Km(25), Pk = 0.7f, Damage = 100, ReloadSec = 1f, TurnRateDeg = 35, MaxPerTarget = 2, Rcs = 0.1 };
        public static readonly WeaponDef Essm = new() { Name = "RIM-162 ESSM", ShortName = "ESSM", Seeker = "полуактивная РЛ", Targets = AirMsl, RangeM = Measure.Km(50), SpeedMps = 1360, SeekerRangeM = Measure.Km(15), Pk = 0.75f, Damage = 100, ReloadSec = 1f, TurnRateDeg = 45, MaxPerTarget = 2 };
        public static readonly WeaponDef Phalanx = new() { Name = "Mk 15 Phalanx CIWS Block 1B", ShortName = "Phalanx", Seeker = "РЛС управления огнём", Targets = AirMsl, RangeM = 2000, SpeedMps = 1100, SeekerRangeM = 2500, Pk = 0.3f, Damage = 100, ReloadSec = 0.5f, TurnRateDeg = 90, MaxPerTarget = 3, IsGun = true };
        public static readonly WeaponDef Nsm = new() { Name = "Naval Strike Missile", ShortName = "NSM", Seeker = "ИК (тепловизионная)", Targets = TargetMask.Surface, RangeM = Measure.Km(185), SpeedMps = 280, CruiseAltM = 5, SeekerRangeM = Measure.Km(25), Pk = 0.85f, Damage = 40, Salvo = 2, MaxPerTarget = 6, ReloadSec = 3f, TurnRateDeg = 10, Rcs = 0.01 };
        public static readonly WeaponDef Aim120 = new() { Name = "AIM-120C-7 AMRAAM", ShortName = "AIM-120C-7", Seeker = "активная РЛ", Targets = TargetMask.Air, RangeM = Measure.Km(105), SpeedMps = 1360, SeekerRangeM = Measure.Km(18), Pk = 0.65f, Damage = 100, ReloadSec = 3f, TurnRateDeg = 40, MaxPerTarget = 2 };

        public static readonly WeaponDef Granit = new() { Name = "П-700 «Гранит» (3М45)", ShortName = "П-700 «Гранит»", Seeker = "активная РЛ", Targets = TargetMask.Surface, RangeM = Measure.Km(550), SpeedMps = 750, CruiseAltM = 14000, TerminalAltM = 25, TerminalRangeM = Measure.Km(80), SeekerRangeM = Measure.Km(60), Pk = 0.8f, Damage = 90, Salvo = 4, MaxPerTarget = 12, ReloadSec = 2f, TurnRateDeg = 6, Rcs = 0.5 };
        public static readonly WeaponDef FortM = new() { Name = "48Н6Е2 (С-300ФМ «Форт-М»)", ShortName = "48Н6Е2", Seeker = "полуактивная РЛ (TVM)", Targets = AirMsl, RangeM = Measure.Km(150), SpeedMps = 2000, SeekerRangeM = Measure.Km(30), Pk = 0.8f, Damage = 100, ReloadSec = 1.5f, TurnRateDeg = 30, MaxPerTarget = 2, Rcs = 0.2 };
        public static readonly WeaponDef Fort = new() { Name = "5В55РМ (С-300Ф «Форт»)", ShortName = "5В55РМ", Seeker = "радиокомандное (TVM)", Targets = AirMsl, RangeM = Measure.Km(90), SpeedMps = 1700, SeekerRangeM = Measure.Km(25), Pk = 0.7f, Damage = 100, ReloadSec = 1.5f, TurnRateDeg = 30, MaxPerTarget = 2, Rcs = 0.2 };
        public static readonly WeaponDef Kinzhal = new() { Name = "9М330 (ЗРК «Кинжал»)", ShortName = "9М330 «Кинжал»", Seeker = "радиокомандное", Targets = AirMsl, RangeM = Measure.Km(12), SpeedMps = 850, SeekerRangeM = Measure.Km(6), Pk = 0.65f, Damage = 100, ReloadSec = 1f, TurnRateDeg = 50, MaxPerTarget = 2 };
        public static readonly WeaponDef Kashtan = new() { Name = "ЗРАК «Каштан» (9М311 + 2×30 мм)", ShortName = "«Каштан»", Seeker = "радиокомандное / артиллерия", Targets = AirMsl, RangeM = 8000, SpeedMps = 900, SeekerRangeM = 9000, Pk = 0.4f, Damage = 100, ReloadSec = 0.7f, TurnRateDeg = 90, MaxPerTarget = 3, IsGun = true };
        public static readonly WeaponDef Ak630 = new() { Name = "АК-630М (30 мм)", ShortName = "АК-630М", Seeker = "РЛС МР-123 «Вымпел»", Targets = AirMsl, RangeM = 4000, SpeedMps = 900, SeekerRangeM = 4500, Pk = 0.3f, Damage = 100, ReloadSec = 0.6f, TurnRateDeg = 90, MaxPerTarget = 3, IsGun = true };
        public static readonly WeaponDef Kh22 = new() { Name = "Х-22 (Kh-22)", ShortName = "Х-22", Seeker = "активная РЛ", Targets = TargetMask.Surface, RangeM = Measure.Km(500), SpeedMps = 1100, CruiseAltM = 22000, TerminalAltM = 0, TerminalRangeM = Measure.Km(70), SeekerRangeM = Measure.Km(60), Pk = 0.7f, Damage = 100, Salvo = 2, MaxPerTarget = 6, ReloadSec = 2f, TurnRateDeg = 5, Rcs = 1.0 };
        public static readonly WeaponDef R27er = new() { Name = "Р-27ЭР", ShortName = "Р-27ЭР", Seeker = "полуактивная РЛ", Targets = TargetMask.Air, RangeM = Measure.Km(80), SpeedMps = 1300, SeekerRangeM = Measure.Km(25), Pk = 0.5f, Damage = 100, ReloadSec = 3f, TurnRateDeg = 35, MaxPerTarget = 2 };
        public static readonly WeaponDef R73 = new() { Name = "Р-73", ShortName = "Р-73", Seeker = "ИК", Targets = TargetMask.Air, RangeM = Measure.Km(30), SpeedMps = 900, SeekerRangeM = Measure.Km(15), Pk = 0.7f, Damage = 100, ReloadSec = 2f, TurnRateDeg = 60, MaxPerTarget = 2 };

        // ================= ПЛАТФОРМЫ: НАТО =================
        public static readonly UnitClass BurkeIIA = new()
        {
            Name = "Эсминец УРО типа «Арли Бёрк» (Flight IIA)", ShortName = "Arleigh Burke IIA", TypeName = "Эсминец УРО", Nation = "США",
            Domain = Domain.Surface, MaxSpeedKts = 31, CruiseSpeedKts = 16, TurnRateDeg = 2f, AccelMps2 = 0.12f, Rcs = 15000, MaxHp = 130, ScoreValue = 150,
            Sensors = new[] { Spy1D, Slq32 },
            Mounts = new[] { new MountDef(Sm2, 64), new MountDef(Essm, 32), new MountDef(Phalanx, 60) }
        };
        public static readonly UnitClass Nansen = new()
        {
            Name = "Фрегат типа «Фритьоф Нансен»", ShortName = "Fridtjof Nansen", TypeName = "Фрегат УРО", Nation = "Норвегия",
            Domain = Domain.Surface, MaxSpeedKts = 27, CruiseSpeedKts = 16, TurnRateDeg = 2.5f, AccelMps2 = 0.14f, Rcs = 8000, MaxHp = 90, ScoreValue = 100,
            Sensors = new[] { Spy1F, NansenEsm },
            Mounts = new[] { new MountDef(Essm, 32), new MountDef(Nsm, 8) }
        };
        public static readonly UnitClass E3 = new()
        {
            Name = "Самолёт ДРЛО E-3A Sentry", ShortName = "E-3A Sentry", TypeName = "Самолёт ДРЛО", Nation = "НАТО",
            Domain = Domain.Air, MaxSpeedKts = 460, CruiseSpeedKts = 360, DefaultAltM = 9000, TurnRateDeg = 2.5f, AccelMps2 = 2f, ClimbMps = 15f, Rcs = 70, MaxHp = 30, ScoreValue = 80,
            Sensors = new[] { Apy2, Ayr1 }
        };
        public static readonly UnitClass F35A = new()
        {
            Name = "Истребитель F-35A Lightning II", ShortName = "F-35A", TypeName = "Истребитель", Nation = "Норвегия",
            Domain = Domain.Air, MaxSpeedKts = 1050, CruiseSpeedKts = 480, DefaultAltM = 10000, TurnRateDeg = 9f, AccelMps2 = 7f, ClimbMps = 150f, Rcs = 0.005, MaxHp = 25, ScoreValue = 60,
            Sensors = new[] { Apg81 },
            Mounts = new[] { new MountDef(Aim120, 4) }
        };

        // ================= ПЛАТФОРМЫ: РОССИЯ =================
        public static readonly UnitClass Kirov = new()
        {
            Name = "Тяжёлый атомный ракетный крейсер пр. 1144.2 «Орлан»", ShortName = "пр. 1144.2 «Орлан»", TypeName = "Ракетный крейсер", Nation = "Россия",
            Domain = Domain.Surface, MaxSpeedKts = 32, CruiseSpeedKts = 18, TurnRateDeg = 1.6f, AccelMps2 = 0.09f, Rcs = 60000, MaxHp = 200, ScoreValue = 250,
            Sensors = new[] { FregatMA, ShipEsmRu },
            Mounts = new[] { new MountDef(Granit, 20), new MountDef(FortM, 46), new MountDef(Fort, 48), new MountDef(Kinzhal, 128), new MountDef(Kashtan, 96) }
        };
        public static readonly UnitClass Udaloy = new()
        {
            Name = "Большой противолодочный корабль пр. 1155", ShortName = "пр. 1155 «Фрегат»", TypeName = "БПК", Nation = "Россия",
            Domain = Domain.Surface, MaxSpeedKts = 29, CruiseSpeedKts = 16, TurnRateDeg = 2.2f, AccelMps2 = 0.13f, Rcs = 20000, MaxHp = 110, ScoreValue = 110,
            Sensors = new[] { FregatMA2, ShipEsmRu },
            Mounts = new[] { new MountDef(Kinzhal, 64), new MountDef(Ak630, 60) }
        };
        public static readonly UnitClass Tu22M3 = new()
        {
            Name = "Дальний бомбардировщик-ракетоносец Ту-22М3", ShortName = "Ту-22М3", TypeName = "Ракетоносец", Nation = "Россия",
            Domain = Domain.Air, MaxSpeedKts = 1080, CruiseSpeedKts = 486, DefaultAltM = 11000, TurnRateDeg = 3.5f, AccelMps2 = 4f, ClimbMps = 40f, Rcs = 20, MaxHp = 40, ScoreValue = 80,
            Sensors = new[] { PnaD, AirEsmRu },
            Mounts = new[] { new MountDef(Kh22, 2) }
        };
        public static readonly UnitClass Su33 = new()
        {
            Name = "Корабельный истребитель Су-33", ShortName = "Су-33", TypeName = "Истребитель", Nation = "Россия",
            Domain = Domain.Air, MaxSpeedKts = 1250, CruiseSpeedKts = 480, DefaultAltM = 10500, TurnRateDeg = 10f, AccelMps2 = 8f, ClimbMps = 200f, Rcs = 12, MaxHp = 25, ScoreValue = 50,
            Sensors = new[] { N001K },
            Mounts = new[] { new MountDef(R27er, 4), new MountDef(R73, 4) }
        };

        static readonly Dictionary<WeaponDef, UnitClass> missileClasses = new();

        /// <summary>Класс «платформы» для ракеты/снаряда в полёте.</summary>
        public static UnitClass MissileClass(WeaponDef w)
        {
            if (!missileClasses.TryGetValue(w, out var c))
            {
                c = new UnitClass
                {
                    Name = w.Name, ShortName = w.ShortName, TypeName = w.IsGun ? "Снаряд" : "Ракета", Domain = Domain.Missile,
                    MaxSpeedKts = Measure.ToKts(w.SpeedMps), CruiseSpeedKts = Measure.ToKts(w.SpeedMps),
                    DefaultAltM = w.CruiseAltM, TurnRateDeg = w.TurnRateDeg, AccelMps2 = 200f, ClimbMps = 400f,
                    Rcs = w.Rcs, MaxHp = 1f, ScoreValue = 2, Detectable = !w.IsGun
                };
                missileClasses[w] = c;
            }
            return c;
        }
    }
}
