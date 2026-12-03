using System.Collections.Generic;
using UnityEngine;

namespace NavalCommand.Sim
{
    /// <summary>Сторона конфликта: отношения, доктрина огня и общая (по линиям связи) картина обстановки.</summary>
    public sealed class Side
    {
        readonly Dictionary<Side, Relation> relations = new();

        public Side(int index, string name, Color color) { Index = index; Name = name; Color = color; }

        public int Index { get; }
        public string Name { get; }
        public Color Color { get; }
        public bool IsPlayer { get; set; }

        public WeaponControl Wcs = WeaponControl.Tight;
        public int Score;
        public double LastMissileAlert = double.NegativeInfinity;

        /// <summary>Контакты стороны, ключ — реальная цель (для игрока недоступна напрямую).</summary>
        public readonly Dictionary<Unit, Contact> Contacts = new();

        public Relation RelationTo(Side other) =>
            other == this ? Relation.Friendly : relations.TryGetValue(other, out var r) ? r : Relation.Neutral;

        public void SetRelation(Side other, Relation r) => relations[other] = r;
    }
}
