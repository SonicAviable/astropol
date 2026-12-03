using System;
using System.Collections.Generic;
using NavalCommand.Core;
using UnityEngine;

namespace NavalCommand.Sim
{
    /// <summary>Мир симуляции. Не зависит от сцены: всё отображение читает его состояние.</summary>
    public sealed class SimWorld
    {
        const double MaxStep = 0.5;
        double endTimer;

        public SimWorld(DateTime startUtc, int seed)
        {
            Clock = new GameClock(startUtc);
            Rng = new System.Random(seed);
        }

        public GameClock Clock { get; }
        public System.Random Rng { get; }
        public double Time => Clock.SimTime;
        public Side Player { get; private set; }
        public string Result { get; private set; }

        public readonly List<Side> Sides = new();
        public readonly List<Unit> Units = new();
        public readonly EventLog Log = new();
        public string Name = "", Briefing = "";

        /// <summary>Условие окончания: вернуть текст итога или null.</summary>
        public Func<SimWorld, string> EndCheck;

        /// <summary>Подрыв боевой части: место, попадание, носитель (ракета), цель.</summary>
        public event Action<GeoPoint, bool, Unit, Unit> Detonation;
        internal void RaiseDetonation(GeoPoint at, bool hit, Unit weapon, Unit target) => Detonation?.Invoke(at, hit, weapon, target);

        /// <summary>Выбор стороны игрока: ей — режим «огонь ограничен», остальным — ИИ со свободным огнём.</summary>
        public void SetPlayer(Side player)
        {
            Player = player;
            foreach (var s in Sides)
            {
                s.IsPlayer = s == player;
                s.Wcs = s.IsPlayer ? WeaponControl.Tight : WeaponControl.Free;
            }
        }

        public Side AddSide(string name, Color color, bool player = false)
        {
            var s = new Side(Sides.Count, name, color) { IsPlayer = player };
            Sides.Add(s);
            if (player) Player = s;
            return s;
        }

        public T Add<T>(T unit) where T : Unit { Units.Add(unit); return unit; }

        /// <summary>Сообщение в журнал — только если оно касается игрока (side == null — для всех).</summary>
        public void Notify(Side side, Severity severity, string text)
        {
            if (side == null || side.IsPlayer) Log.Add(Time, severity, text);
        }

        public void Update(float realDelta)
        {
            double dt = Clock.FrameDelta(realDelta);
            if (dt <= 0) return;
            int n = Math.Max(1, (int)Math.Ceiling(dt / MaxStep));
            for (int i = 0; i < n && !Clock.Paused; i++) Step(dt / n);
        }

        public void Step(double dt)
        {
            Clock.Tick(dt);
            MovementSystem.Step(this, dt);
            SensorSystem.Step(this, dt);
            CombatSystem.Step(this, dt);
            Cleanup();

            if (Result != null || EndCheck == null || (endTimer -= dt) > 0) return;
            endTimer = 5;
            Result = EndCheck(this);
            if (Result == null) return;
            Clock.SetSpeed(0);
            Notify(null, Severity.Info, Result);
        }

        public int CountInbound(Side side, Unit target)
        {
            int n = 0;
            foreach (var u in Units)
                if (u is Missile m && m.IsAlive && m.Side == side && m.Target == target) n++;
            return n;
        }

        public void Destroy(Unit victim, Unit killer)
        {
            if (victim.Removed) return;
            victim.Hp = 0;
            victim.Removed = true;
            killer.Side.Score += victim.Class.ScoreValue;

            if (victim.Domain == Domain.Missile)
            {
                Notify(killer.Side, Severity.Kill, $"Перехвачена: {NameFor(killer.Side, victim)}.");
                return;
            }
            Notify(victim.Side, Severity.Loss, $"ПОТЕРЯН: «{victim.Name}» ({victim.Class.TypeName}).");
            Notify(killer.Side, Severity.Kill, $"Цель уничтожена: {NameFor(killer.Side, victim)}.");
        }

        public static string NameFor(Side side, Unit target) =>
            side.Contacts.TryGetValue(target, out var c) ? c.DisplayName : target.Class.TypeName;

        void Cleanup()
        {
            for (int i = Units.Count - 1; i >= 0; i--)
            {
                var u = Units[i];
                if (u.IsAlive) continue;
                Units.RemoveAt(i);
                foreach (var s in Sides)
                    if (s.Contacts.TryGetValue(u, out var c)) { c.Lost = true; s.Contacts.Remove(u); }
            }
        }
    }
}
