using System;
using System.Collections.Generic;
using NavalCommand.Sim;

namespace NavalCommand.View
{
    /// <summary>Выделение игрока: свои единицы или один контакт.</summary>
    public sealed class SelectionState
    {
        public readonly List<Unit> Units = new();
        public Contact Contact { get; private set; }
        public event Action Changed;

        public bool Contains(Unit u) => Units.Contains(u);

        public void Clear()
        {
            Units.Clear();
            Contact = null;
            Changed?.Invoke();
        }

        public void Select(Unit u, bool additive)
        {
            Contact = null;
            if (!additive) Units.Clear();
            if (additive && Units.Contains(u)) Units.Remove(u);
            else Units.Add(u);
            Changed?.Invoke();
        }

        public void SetUnits(IEnumerable<Unit> units, bool additive)
        {
            Contact = null;
            if (!additive) Units.Clear();
            foreach (var u in units) if (!Units.Contains(u)) Units.Add(u);
            Changed?.Invoke();
        }

        public void SelectContact(Contact c)
        {
            Units.Clear();
            Contact = c;
            Changed?.Invoke();
        }

        /// <summary>Убирает погибшие единицы и забытые контакты.</summary>
        public void Prune()
        {
            int removed = Units.RemoveAll(u => !u.IsAlive);
            if (Contact != null && !Contact.Owner.Contacts.ContainsKey(Contact.Target)) { Contact = null; removed++; }
            if (removed > 0) Changed?.Invoke();
        }
    }
}
