using System;
using NavalCommand.Core;
using NavalCommand.Sim;
using UnityEngine;

namespace NavalCommand.Scenario
{
    /// <summary>
    /// «Северный рубеж» — гипотетический учебный сценарий в Норвежском море.
    /// Корабельная группа НАТО против ударной группы Северного флота и морской ракетоносной авиации.
    /// Сторону игрок выбирает на брифинге.
    /// </summary>
    public static class DemoScenario
    {
        public static SimWorld Create()
        {
            var w = new SimWorld(new DateTime(2026, 12, 3, 5, 30, 0, DateTimeKind.Utc), 20261203)
            {
                Name = "Северный рубеж",
                Briefing =
                    "<b>Гипотетический сценарий.</b> Норвежское море, полярная ночь, 05:30 UTC.\n\n" +
                    "<b>НАТО.</b> Корабельная группа — эсминец ВМС США USS Roosevelt (DDG-80) и фрегаты ВМС Норвегии " +
                    "Fridtjof Nansen (F310) и Thor Heyerdahl (F314) — выдвигается на северо-восток. Воздушное прикрытие: " +
                    "самолёт ДРЛО E-3A и пара F-35A с авиабазы Эвенес. Задача: сохранить группу и сорвать удар.\n\n" +
                    "<b>Россия.</b> Ударная группа Северного флота — ТАРКР «Пётр Великий» и БПК «Североморск» — и четыре Ту-22М3 " +
                    "с ракетами Х-22 под прикрытием Су-33. Задача: уничтожить корабельную группу противника.\n\n" +
                    "<b>Особенности.</b> Низколетящие ракеты появляются из-за радиогоризонта в 30–40 км от корабля. " +
                    "Включённые РЛС засекаются средствами радиоразведки на дальностях больше собственной дальности РЛС. " +
                    "F-35A почти не виден для РЛС Су-33 — используйте это."
            };

            var nato = w.AddSide("НАТО", new Color(0.45f, 0.78f, 1f));
            var rus = w.AddSide("Россия", new Color(1f, 0.38f, 0.33f));
            nato.SetRelation(rus, Relation.Hostile);
            rus.SetRelation(nato, Relation.Hostile);
            w.SetPlayer(nato);

            // ---------------- НАТО ----------------
            var group = new GeoPoint(69.6, 7.5);
            var goal = new GeoPoint(71.2, 13.0);
            var evenes = new GeoPoint(68.49, 16.68);
            var orland = new GeoPoint(63.70, 9.60);

            Ship(w, nato, UnitDatabase.BurkeIIA, "USS Roosevelt (DDG-80)", group, goal);
            Ship(w, nato, UnitDatabase.Nansen, "KNM Fridtjof Nansen (F310)", Geo.Destination(group, 20, 12000), Geo.Destination(goal, 20, 12000));
            Ship(w, nato, UnitDatabase.Nansen, "KNM Thor Heyerdahl (F314)", Geo.Destination(group, 110, 12000), Geo.Destination(goal, 110, 12000));

            var aew = Geo.Destination(group, 60, 110000);
            Air(w, nato, UnitDatabase.E3, "E-3A «MAGIC 71»", Geo.Destination(group, 40, 50000), orland,
                Geo.Destination(aew, 0, 45000), Geo.Destination(aew, 180, 45000));

            var cap = Geo.Destination(group, 65, 230000);
            Air(w, nato, UnitDatabase.F35A, "F-35A «VIKING 11»", Geo.Destination(cap, 270, 30000), evenes,
                Geo.Destination(cap, 0, 35000), Geo.Destination(cap, 180, 35000));
            Air(w, nato, UnitDatabase.F35A, "F-35A «VIKING 12»", Geo.Destination(cap, 90, 30000), evenes,
                Geo.Destination(cap, 180, 35000), Geo.Destination(cap, 0, 35000));

            // ---------------- Россия ----------------
            var olenya = new GeoPoint(68.15, 33.46);
            var severomorsk3 = new GeoPoint(69.02, 33.42);
            var strikeStart = new GeoPoint(72.7, 27.5);
            var ingress = new GeoPoint(71.9, 19.0);
            var egress = new GeoPoint(70.8, 11.5);
            for (int i = 0; i < 4; i++)
            {
                var start = Geo.Destination(strikeStart, 90 + 180 * (i % 2), 9000 * (i / 2 + 1));
                Air(w, rus, UnitDatabase.Tu22M3, $"Ту-22М3 борт {31 + i}", start, olenya, ingress, egress).LoopWaypoints = false;
            }
            for (int i = 0; i < 2; i++)
            {
                var start = Geo.Destination(strikeStart, 255, 40000 + 12000 * i);
                Air(w, rus, UnitDatabase.Su33, $"Су-33 борт {77 + i}", start, severomorsk3, ingress, egress).LoopWaypoints = false;
            }

            var sag = new GeoPoint(73.4, 21.0);
            var sagGoal = new GeoPoint(72.2, 13.5);
            Ship(w, rus, UnitDatabase.Kirov, "ТАРКР «Пётр Великий» (099)", sag, sagGoal);
            Ship(w, rus, UnitDatabase.Udaloy, "БПК «Североморск» (619)", Geo.Destination(sag, 230, 10000), Geo.Destination(sagGoal, 230, 10000));

            w.EndCheck = world => Evaluate(world, nato, rus);
            return w;
        }

        static string Evaluate(SimWorld w, Side nato, Side rus)
        {
            int natoShips = 0, rusShips = 0, rusStrike = 0;
            foreach (var u in w.Units)
            {
                if (!u.IsAlive) continue;
                if (u.Domain == Domain.Surface) { if (u.Side == nato) natoShips++; else if (u.Side == rus) rusShips++; }
                if (u.Side == rus && u.Class == UnitDatabase.Tu22M3 && !u.Rtb) rusStrike++;
            }

            Side winner = null;
            string why = null;
            if (natoShips == 0) { winner = rus; why = "Корабельная группа НАТО уничтожена."; }
            else if (rusShips == 0 && rusStrike == 0) { winner = nato; why = "Ударные силы Северного флота уничтожены."; }
            else if (w.Time >= 6 * 3600) { winner = nato.Score >= rus.Score ? nato : rus; why = "Истекло время сценария, итог — по счёту."; }
            if (winner == null) return null;

            return winner == w.Player ? $"ПОБЕДА. {why}" : $"ПОРАЖЕНИЕ. {why}";
        }

        static Unit Ship(SimWorld w, Side side, UnitClass cls, string name, GeoPoint at, GeoPoint dest)
        {
            var u = w.Add(new Unit(cls, side, name, at, Geo.Bearing(at, dest)));
            u.Waypoints.Add(dest);
            return u;
        }

        static Unit Air(SimWorld w, Side side, UnitClass cls, string name, GeoPoint at, GeoPoint home, params GeoPoint[] route)
        {
            var u = w.Add(new Unit(cls, side, name, at, route.Length > 0 ? Geo.Bearing(at, route[0]) : 0));
            u.Home = home;
            u.Waypoints.AddRange(route);
            u.LoopWaypoints = true;
            return u;
        }
    }
}
