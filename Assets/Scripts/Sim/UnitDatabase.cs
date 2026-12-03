using System.Collections.Generic;
using NavalCommand.Core;

namespace NavalCommand.Sim
{
    /// <summary>Встроенная база платформ и вооружения. Названия вымышленные, порядок ТТХ — реалистичный.</summary>
    public static class UnitDatabase
    {
        const TargetMask AirMsl = TargetMask.Air | TargetMask.Missile;
        const TargetMask All = TargetMask.Air | TargetMask.Missile | TargetMask.Surface;

        // ---------- Датчики ----------
        public static readonly SensorDef ShipRadarLarge = new() { Name = "МФ РЛС «Купол»", Kind = SensorKind.Radar, RangeM = Measure.Km(320), Targets = All, SweepSec = 2f, MastHeightM = 32 };
        public static readonly SensorDef ShipRadarMedium = new() { Name = "РЛС «Пурга»", Kind = SensorKind.Radar, RangeM = Measure.Km(200), Targets = All, SweepSec = 3f, MastHeightM = 24 };
        public static readonly SensorDef AewRadar = new() { Name = "РЛК ДРЛО «Горизонт»", Kind = SensorKind.Radar, RangeM = Measure.Km(420), Targets = All, SweepSec = 10f };
        public static readonly SensorDef FighterRadar = new() { Name = "БРЛС «Сапсан»", Kind = SensorKind.Radar, RangeM = Measure.Km(150), Targets = All, SweepSec = 2f };
        public static readonly SensorDef BomberRadar = new() { Name = "БРЛС «Обзор»", Kind = SensorKind.Radar, RangeM = Measure.Km(330), Targets = TargetMask.Surface, SweepSec = 6f };
        public static readonly SensorDef ShipEsm = new() { Name = "СРТР «Вымпел»", Kind = SensorKind.Esm, RangeM = Measure.Km(550), Targets = All, SweepSec = 5f, MastHeightM = 30 };
        public static readonly SensorDef AirEsm = new() { Name = "СРТР «Пеленг»", Kind = SensorKind.Esm, RangeM = Measure.Km(600), Targets = All, SweepSec = 5f };

        // ---------- Вооружение ----------
        public static readonly WeaponDef SamLong = new() { Name = "ЗУР большой дальности «Шквал»", ShortName = "ЗУР «Шквал»", Targets = AirMsl, RangeM = Measure.Km(150), SpeedMps = 1300, SeekerRangeM = Measure.Km(25), Pk = 0.75f, Damage = 100, ReloadSec = 2f, TurnRateDeg = 35, MaxPerTarget = 2 };
        public static readonly WeaponDef SamMedium = new() { Name = "ЗУР средней дальности «Вихрь»", ShortName = "ЗУР «Вихрь»", Targets = AirMsl, RangeM = Measure.Km(50), SpeedMps = 1000, SeekerRangeM = Measure.Km(15), Pk = 0.7f, Damage = 100, ReloadSec = 1.5f, TurnRateDeg = 40, MaxPerTarget = 2 };
        public static readonly WeaponDef Ciws = new() { Name = "Зенитный артиллерийский комплекс «Рой»", ShortName = "ЗАК «Рой»", Targets = AirMsl, RangeM = 3500, SpeedMps = 1100, SeekerRangeM = 4000, Pk = 0.35f, Damage = 100, ReloadSec = 0.6f, TurnRateDeg = 90, MaxPerTarget = 3, IsGun = true };
        public static readonly WeaponDef AshmShip = new() { Name = "Противокорабельная ракета «Гарпия»", ShortName = "ПКР «Гарпия»", Targets = TargetMask.Surface, RangeM = Measure.Km(180), SpeedMps = 290, CruiseAltM = 8, SeekerRangeM = Measure.Km(30), Pk = 0.8f, Damage = 45, Salvo = 2, MaxPerTarget = 4, ReloadSec = 4f, TurnRateDeg = 8 };
        public static readonly WeaponDef AshmHeavy = new() { Name = "ПКР большой дальности «Молот»", ShortName = "ПКР «Молот»", Targets = TargetMask.Surface, RangeM = Measure.Km(500), SpeedMps = 750, CruiseAltM = 15, SeekerRangeM = Measure.Km(45), Pk = 0.75f, Damage = 70, Salvo = 4, MaxPerTarget = 8, ReloadSec = 3f, TurnRateDeg = 6, Rcs = 0.1 };
        public static readonly WeaponDef AshmAir = new() { Name = "Авиационная ПКР «Клинок»", ShortName = "АПКР «Клинок»", Targets = TargetMask.Surface, RangeM = Measure.Km(300), SpeedMps = 900, CruiseAltM = 12, SeekerRangeM = Measure.Km(35), Pk = 0.7f, Damage = 60, Salvo = 2, MaxPerTarget = 6, ReloadSec = 2f, TurnRateDeg = 8 };
        public static readonly WeaponDef Aam = new() { Name = "УР «воздух-воздух» «Стрела-М»", ShortName = "УР В-В «Стрела-М»", Targets = TargetMask.Air, RangeM = Measure.Km(110), SpeedMps = 1200, SeekerRangeM = Measure.Km(20), Pk = 0.65f, Damage = 100, ReloadSec = 3f, TurnRateDeg = 40, MaxPerTarget = 2 };

        // ---------- Платформы ----------
        public static readonly UnitClass AawDestroyer = new() { Name = "Эсминец ПВО типа «Адмирал»", TypeName = "Эсминец", Domain = Domain.Surface, MaxSpeedKts = 30, CruiseSpeedKts = 16, TurnRateDeg = 2f, AccelMps2 = 0.12f, Rcs = 80, MaxHp = 130, ScoreValue = 120, Sensors = new[] { ShipRadarLarge, ShipEsm }, Mounts = new[] { new MountDef(SamLong, 48), new MountDef(SamMedium, 32), new MountDef(Ciws, 80) } };
        public static readonly UnitClass Frigate = new() { Name = "Фрегат УРО типа «Страж»", TypeName = "Фрегат", Domain = Domain.Surface, MaxSpeedKts = 29, CruiseSpeedKts = 16, TurnRateDeg = 2.5f, AccelMps2 = 0.14f, Rcs = 50, MaxHp = 90, ScoreValue = 80, Sensors = new[] { ShipRadarMedium, ShipEsm }, Mounts = new[] { new MountDef(SamMedium, 32), new MountDef(AshmShip, 8), new MountDef(Ciws, 60) } };
        public static readonly UnitClass Aew = new() { Name = "Самолёт ДРЛО «Дозор»", TypeName = "Самолёт ДРЛО", Domain = Domain.Air, MaxSpeedKts = 340, CruiseSpeedKts = 300, DefaultAltM = 9000, TurnRateDeg = 2.5f, AccelMps2 = 2f, ClimbMps = 15f, Rcs = 30, MaxHp = 30, ScoreValue = 60, Sensors = new[] { AewRadar, AirEsm } };
        public static readonly UnitClass Fighter = new() { Name = "Истребитель «Беркут»", TypeName = "Истребитель", Domain = Domain.Air, MaxSpeedKts = 1300, CruiseSpeedKts = 480, DefaultAltM = 10000, TurnRateDeg = 10f, AccelMps2 = 8f, ClimbMps = 150f, Rcs = 3, MaxHp = 25, ScoreValue = 40, Sensors = new[] { FighterRadar }, Mounts = new[] { new MountDef(Aam, 6) } };

        public static readonly UnitClass MissileCruiser = new() { Name = "Ракетный крейсер типа «Вал»", TypeName = "Ракетный крейсер", Domain = Domain.Surface, MaxSpeedKts = 32, CruiseSpeedKts = 16, TurnRateDeg = 1.8f, AccelMps2 = 0.1f, Rcs = 120, MaxHp = 160, ScoreValue = 150, Sensors = new[] { ShipRadarLarge, ShipEsm }, Mounts = new[] { new MountDef(AshmHeavy, 16), new MountDef(SamLong, 64), new MountDef(Ciws, 80) } };
        public static readonly UnitClass Destroyer = new() { Name = "Эсминец типа «Буря»", TypeName = "Эсминец", Domain = Domain.Surface, MaxSpeedKts = 32, CruiseSpeedKts = 16, TurnRateDeg = 2.2f, AccelMps2 = 0.13f, Rcs = 70, MaxHp = 110, ScoreValue = 100, Sensors = new[] { ShipRadarMedium, ShipEsm }, Mounts = new[] { new MountDef(SamMedium, 48), new MountDef(AshmShip, 8), new MountDef(Ciws, 60) } };
        public static readonly UnitClass Bomber = new() { Name = "Ракетоносец «Кондор»", TypeName = "Ракетоносец", Domain = Domain.Air, MaxSpeedKts = 1100, CruiseSpeedKts = 470, DefaultAltM = 11000, TurnRateDeg = 4f, AccelMps2 = 4f, ClimbMps = 40f, Rcs = 25, MaxHp = 40, ScoreValue = 60, Sensors = new[] { BomberRadar, AirEsm }, Mounts = new[] { new MountDef(AshmAir, 2) } };
        public static readonly UnitClass EscortFighter = new() { Name = "Истребитель «Стриж»", TypeName = "Истребитель", Domain = Domain.Air, MaxSpeedKts = 1300, CruiseSpeedKts = 480, DefaultAltM = 10500, TurnRateDeg = 10f, AccelMps2 = 8f, ClimbMps = 150f, Rcs = 3, MaxHp = 25, ScoreValue = 40, Sensors = new[] { FighterRadar }, Mounts = new[] { new MountDef(Aam, 4) } };

        static readonly Dictionary<WeaponDef, UnitClass> missileClasses = new();

        /// <summary>Класс «платформы» для ракеты/снаряда в полёте.</summary>
        public static UnitClass MissileClass(WeaponDef w)
        {
            if (!missileClasses.TryGetValue(w, out var c))
            {
                c = new UnitClass
                {
                    Name = w.Name, TypeName = w.IsGun ? "Снаряд" : "Ракета", Domain = Domain.Missile,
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
