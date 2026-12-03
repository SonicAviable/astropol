using System;

namespace NavalCommand.Sim
{
    public enum Domain { Surface, Air, Subsurface, Land, Missile }
    public enum Relation { Friendly, Neutral, Unknown, Hostile }
    public enum WeaponControl { Hold, Tight, Free }
    public enum SensorKind { Radar, Esm }
    public enum Severity { Info, Contact, Warning, Combat, Loss, Kill }
    public enum Throttle { Stop, Cruise, Flank }

    [Flags]
    public enum TargetMask { None = 0, Surface = 1, Air = 2, Missile = 4, Subsurface = 8, Land = 16 }

    public static class SimText
    {
        public static TargetMask Mask(this Domain d) => d switch
        {
            Domain.Surface => TargetMask.Surface,
            Domain.Air => TargetMask.Air,
            Domain.Missile => TargetMask.Missile,
            Domain.Subsurface => TargetMask.Subsurface,
            _ => TargetMask.Land
        };

        public static string Ru(this Relation r) => r switch
        {
            Relation.Friendly => "свой",
            Relation.Neutral => "нейтральный",
            Relation.Hostile => "противник",
            _ => "не опознан"
        };

        public static string Ru(this WeaponControl w) => w switch
        {
            WeaponControl.Hold => "ЗАПРЕЩЁН",
            WeaponControl.Tight => "ОГРАНИЧЕН",
            _ => "СВОБОДНЫЙ"
        };
    }
}
