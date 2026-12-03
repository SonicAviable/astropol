using System;
using NavalCommand.Core;
using NavalCommand.Sim;
using UnityEngine;

namespace NavalCommand.Scenario
{
    /// <summary>Учебный сценарий «Северный рубеж»: КУГ синих против ракетоносцев и корабельной группы красных.</summary>
    public static class DemoScenario
    {
        public static SimWorld Create()
        {
            var w = new SimWorld(new DateTime(2026, 12, 3, 5, 30, 0, DateTimeKind.Utc), 20261203)
            {
                Name = "Северный рубеж",
                Briefing =
                    "<b>Обстановка.</b> Корабельная группа синих — эсминец ПВО «Адмирал Северов» и фрегаты «Стойкий» и «Резвый» — " +
                    "выдвигается в Норвежское море. Разведка докладывает о выходе в море отряда противника с ракетным крейсером " +
                    "и о подготовке группы ракетоносцев под прикрытием истребителей.\n\n" +
                    "<b>Задача.</b> Сохранить корабли группы и сорвать удар противника.\n\n" +
                    "<b>Силы.</b> Самолёт ДРЛО «Дозор-1» в зоне дежурства, пара истребителей «Беркут» на рубеже патрулирования.\n\n" +
                    "<b>Указания.</b> Огонь ОГРАНИЧЕН — только по опознанным целям противника (F — сменить режим). " +
                    "РЛС демаскируют носитель для средств радиоразведки (R — радиомолчание). " +
                    "Ракетоносцы стреляют с дальности больше дальности ваших ЗУР — перехватывайте их истребителями до рубежа пуска."
            };

            var blue = w.AddSide("Синие", new Color(0.45f, 0.78f, 1f), player: true);
            var red = w.AddSide("Красные", new Color(1f, 0.38f, 0.33f));
            blue.SetRelation(red, Relation.Hostile);
            red.SetRelation(blue, Relation.Hostile);
            blue.Wcs = WeaponControl.Tight;
            red.Wcs = WeaponControl.Free;

            // --- Синие ---
            var sag = new GeoPoint(69.6, 7.5);
            var goal = new GeoPoint(71.2, 13.0);
            var airfield = new GeoPoint(67.27, 14.36);
            Ship(w, blue, UnitDatabase.AawDestroyer, "Адмирал Северов", sag, goal);
            Ship(w, blue, UnitDatabase.Frigate, "Стойкий", Geo.Destination(sag, 20, 12000), Geo.Destination(goal, 20, 12000));
            Ship(w, blue, UnitDatabase.Frigate, "Резвый", Geo.Destination(sag, 110, 12000), Geo.Destination(goal, 110, 12000));

            var aewStation = Geo.Destination(sag, 60, 110000);
            Air(w, blue, UnitDatabase.Aew, "Дозор-1", Geo.Destination(sag, 40, 50000), airfield,
                Geo.Destination(aewStation, 0, 45000), Geo.Destination(aewStation, 180, 45000));

            var cap = Geo.Destination(sag, 65, 230000);
            Air(w, blue, UnitDatabase.Fighter, "Беркут-1", Geo.Destination(cap, 270, 30000), airfield,
                Geo.Destination(cap, 0, 35000), Geo.Destination(cap, 180, 35000));
            Air(w, blue, UnitDatabase.Fighter, "Беркут-2", Geo.Destination(cap, 90, 30000), airfield,
                Geo.Destination(cap, 180, 35000), Geo.Destination(cap, 0, 35000));

            // --- Красные ---
            var redAirfield = new GeoPoint(69.1, 33.4);
            var strikeStart = new GeoPoint(72.7, 27.5);
            var ingress = new GeoPoint(71.9, 19.0);
            var egress = new GeoPoint(70.8, 11.5);
            for (int i = 0; i < 4; i++)
            {
                var start = Geo.Destination(strikeStart, 90 + 180 * (i % 2), 9000 * (i / 2 + 1));
                var b = Air(w, red, UnitDatabase.Bomber, $"Кондор-1{i + 1}", start, redAirfield, ingress, egress);
                b.LoopWaypoints = false;
            }
            for (int i = 0; i < 2; i++)
            {
                var start = Geo.Destination(strikeStart, 255, 40000 + 12000 * i);
                var e = Air(w, red, UnitDatabase.EscortFighter, $"Стриж-2{i + 1}", start, redAirfield, ingress, egress);
                e.LoopWaypoints = false;
            }

            var rsag = new GeoPoint(73.4, 21.0);
            var rgoal = new GeoPoint(72.2, 13.5);
            Ship(w, red, UnitDatabase.MissileCruiser, "Вал", rsag, rgoal);
            Ship(w, red, UnitDatabase.Destroyer, "Буря", Geo.Destination(rsag, 230, 10000), Geo.Destination(rgoal, 230, 10000));

            w.EndCheck = world => Evaluate(world, blue, red);
            return w;
        }

        static string Evaluate(SimWorld w, Side blue, Side red)
        {
            int blueShips = 0, redShips = 0, redStrike = 0;
            foreach (var u in w.Units)
            {
                if (!u.IsAlive) continue;
                if (u.Side == blue && u.Domain == Domain.Surface) blueShips++;
                if (u.Side == red && u.Domain == Domain.Surface) redShips++;
                if (u.Side == red && u.Class == UnitDatabase.Bomber && !u.Rtb) redStrike++;
            }
            if (blueShips == 0) return "ПОРАЖЕНИЕ. Корабельная группа уничтожена.";
            if (redShips == 0 && redStrike == 0) return "ПОБЕДА. Ударные силы противника уничтожены, группа сохранила боеспособность.";
            if (w.Time >= 6 * 3600)
                return blue.Score >= red.Score
                    ? "Время вышло. Тактический успех: группа удержала район."
                    : "Время вышло. Тактическая неудача: потери выше, чем у противника.";
            return null;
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
