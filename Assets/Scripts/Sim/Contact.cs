using NavalCommand.Core;

namespace NavalCommand.Sim
{
    /// <summary>Отметка о цели в картине обстановки стороны: оценка места с ошибкой, классификация, опознавание.</summary>
    public sealed class Contact
    {
        static int nextId;

        public Contact(Unit target, Side owner, double time)
        {
            Id = ++nextId;
            Target = target;
            Owner = owner;
            FirstSeen = LastSeen = time;
        }

        public int Id { get; }
        public Unit Target { get; }
        public Side Owner { get; }

        public GeoPoint Position;
        public double ErrorM, CourseDeg, SpeedMps, AltM;
        public bool RadarTrack, DomainKnown, Classified, ClassKnown, Identified, Lost;
        public Relation Relation = Relation.Unknown;
        public double FirstSeen, LastSeen, LastRadar, TrackStart;
        public string ClassGuess;

        public Domain Domain => Target.Domain;
        public Relation ShownRelation => Identified ? Relation : Relation.Unknown;

        public string DisplayName
        {
            get
            {
                string kind = !DomainKnown ? "ИРИ" : Domain switch
                {
                    Domain.Air => "ВЦ",
                    Domain.Surface => "НЦ",
                    Domain.Subsurface => "ПЛ",
                    Domain.Missile => "Ракета",
                    _ => "НзЦ"
                };
                return Identified && ClassGuess != null ? $"{kind} #{Id} ({ClassGuess})" : $"{kind} #{Id}";
            }
        }
    }
}
