using System;
using System.Linq;
using NavalCommand.Core;
using NavalCommand.Sim;
using NavalCommand.View;
using UnityEngine;
using UnityEngine.UI;

namespace NavalCommand.UI
{
    /// <summary>Правая карточка: своя единица, группа или контакт — ТТХ, датчики, боезапас, задача, команды.</summary>
    public sealed class ObjectCard
    {
        const float Width = 400f;

        readonly HudContext ctx;
        readonly RectTransform panel;
        readonly UiStack stack;
        string signature;
        float timer;

        public ObjectCard(HudContext ctx, Transform root)
        {
            this.ctx = ctx;
            panel = UiKit.At(root, "ObjectCard", UiKit.TopRight, new Vector2(-12, -66), new Vector2(Width, 100));
            UiKit.Panel(panel);
            stack = new UiStack(UiKit.Fill(panel, "Content"), 16f);
            panel.gameObject.SetActive(false);
        }

        public void Update(float dt)
        {
            string sig = Signature();
            if (sig != signature)
            {
                signature = sig;
                stack.Clear();
                panel.gameObject.SetActive(sig != null);
                if (sig != null) Build();
                panel.sizeDelta = new Vector2(Width, stack.Height);
                timer = 0f;
            }
            if ((timer -= dt) > 0f) return;
            timer = 0.2f;
            stack.Refresh();
        }

        string Signature()
        {
            var sel = ctx.Selection;
            if (sel.Units.Count == 1) return "u" + sel.Units[0].Id;
            if (sel.Units.Count > 1) return "g" + string.Join(",", sel.Units.Select(u => u.Id));
            var c = sel.Contact;
            return c == null ? null : $"c{c.Id}:{c.Identified}:{c.Classified}:{c.ClassKnown}";
        }

        void Build()
        {
            var sel = ctx.Selection;
            if (sel.Units.Count == 1) BuildUnit(sel.Units[0]);
            else if (sel.Units.Count > 1) BuildGroup();
            else BuildContact(sel.Contact);
        }

        // ---------- Заголовок ----------
        void Header(Sprite icon, Color iconColor, string title, string subtitle, string tag, Color tagColor)
        {
            var row = stack.Row(56, "Header");
            UiKit.Icon(row, "Icon", UiKit.MidLeft, new Vector2(0, 0), 42, icon).color = iconColor;
            UiKit.AddText(UiKit.Strip(row, "Title", 4, 26, 54, 0), 21, TextAnchor.MiddleLeft, UiKit.TextColor, FontKind.Bold, title).horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.AddText(UiKit.Strip(row, "Sub", 30, 20, 54, 0), 13, TextAnchor.MiddleLeft, UiKit.Dim, FontKind.Regular, subtitle);
            if (tag == null) return;
            var pill = UiKit.At(row, "Tag", UiKit.TopRight, new Vector2(0, -2), new Vector2(90, 20));
            UiKit.AddImage(pill, new Color(tagColor.r, tagColor.g, tagColor.b, 0.16f), true);
            UiKit.AddText(UiKit.Fill(pill, "Text"), 11, TextAnchor.MiddleCenter, tagColor, FontKind.Bold, tag.ToUpperInvariant());
            stack.Space(4);
        }

        // ---------- Своя единица ----------
        void BuildUnit(Unit u)
        {
            Header(SymbolFactory.Get(Relation.Friendly, u.Domain), Color.white, u.Name, u.Class.Name, u.Class.Nation, UiKit.Accent);

            var tiles = stack.Tiles("КУРС", "СКОРОСТЬ", u.Domain == Domain.Air ? "ВЫСОТА" : "ХОД");
            var (_, hpValue, hpBar) = stack.Gauge("Боеспособность");
            var pos = stack.Line(12, UiKit.Dim, FontKind.Mono);
            stack.Updaters.Add(() =>
            {
                if (!u.IsAlive) return;
                tiles[0].text = $"{u.HeadingDeg:000}°";
                tiles[1].text = $"{Measure.ToKts(u.SpeedMps):0} <size=12>уз</size>";
                tiles[2].text = u.Domain == Domain.Air ? $"{u.AltM:0} <size=12>м</size>" : SpeedMode(u);
                hpValue.text = $"{u.HealthFraction * 100:0}%";
                hpBar.Set(u.HealthFraction, ProgressBar.HealthColor(u.HealthFraction));
                pos.text = Geo.FormatLatLon(u.Position);
            });

            stack.Section("ДАТЧИКИ");
            foreach (var s in u.Sensors)
            {
                var def = s.Def;
                var (_, v) = stack.Pair(def.Name);
                stack.Updaters.Add(() =>
                {
                    string range = Measure.Distance(def.Kind == SensorKind.Esm ? def.RangeM : def.Instrumented);
                    v.text = def.Kind == SensorKind.Esm
                        ? UiKit.Paint("ПАССИВ ", UiKit.Dim) + range
                        : (u.RadarActive ? UiKit.Paint("ИЗЛУЧ ", UiKit.Good) : UiKit.Paint("ВЫКЛ  ", UiKit.Warn)) + range;
                });
            }

            if (u.Mounts.Length > 0)
            {
                stack.Section("ВООРУЖЕНИЕ");
                foreach (var m in u.Mounts)
                {
                    var (name, value, bar) = stack.Gauge(m.Weapon.Name);
                    stack.Updaters.Add(() =>
                    {
                        float f = m.Def.Rounds > 0 ? m.Rounds / (float)m.Def.Rounds : 0f;
                        value.text = $"{m.Rounds}/{m.Def.Rounds}  " + UiKit.Paint(Measure.Distance(m.Weapon.RangeM), UiKit.Dim);
                        bar.Set(f, m.Rounds == 0 ? UiKit.Bad : f <= 0.25f ? UiKit.Warn : UiKit.Accent);
                        name.color = m.Rounds == 0 ? UiKit.Faint : UiKit.TextColor;
                    });
                }
            }

            stack.Section("ЗАДАЧА");
            var task = stack.Line(14);
            stack.Updaters.Add(() => task.text = TaskLine(u));

            stack.Space(8);
            Controls();
        }

        static string SpeedMode(Unit u)
        {
            double max = Measure.Kts(u.Class.MaxSpeedKts);
            if (u.DesiredSpeedMps < 0.5) return "СТОП";
            return u.DesiredSpeedMps >= max * 0.9 ? "ПОЛНЫЙ" : u.DesiredSpeedMps <= Measure.Kts(u.Class.CruiseSpeedKts) * 0.8 ? "МАЛЫЙ" : "ЭКОН";
        }

        string TaskLine(Unit u)
        {
            if (u.Rtb) return "Возврат на базу";
            if (u.InterceptContact != null)
                return $"Перехват {u.InterceptContact.DisplayName} · {Measure.Distance(Geo.Distance(u.Position, u.InterceptContact.Position))}";
            if (u.Waypoints.Count > 0)
                return $"{(u.LoopWaypoints ? "Патрулирование" : "Маршрут")} · точек {u.Waypoints.Count} · до следующей {Measure.Distance(Geo.Distance(u.Position, u.Waypoints[0]))}";
            return u.Domain == Domain.Air ? "Барражирование" : "Следует прежним курсом";
        }

        void Controls()
        {
            var sel = ctx.Selection;
            var w = ctx.World;
            var radar = stack.Buttons(34, ("", () => PlayerCommands.ToggleRadar(w, sel.Units)), ("СБРОСИТЬ МАРШРУТ", () => PlayerCommands.ClearRoute(sel.Units)));
            stack.Updaters.Add(() => { if (sel.Units.Count > 0) radar[0].text = sel.Units[0].RadarActive ? "РЛС: ИЗЛУЧЕНИЕ" : "РЛС: МОЛЧАНИЕ"; });
            stack.Buttons(34, ("МАЛЫЙ", () => PlayerCommands.SetThrottle(sel.Units, Throttle.Stop)),
                              ("ЭКОН", () => PlayerCommands.SetThrottle(sel.Units, Throttle.Cruise)),
                              ("ПОЛНЫЙ", () => PlayerCommands.SetThrottle(sel.Units, Throttle.Flank)));
        }

        // ---------- Группа ----------
        void BuildGroup()
        {
            var units = ctx.Selection.Units.ToArray();
            Header(SymbolFactory.Get(Relation.Friendly, units[0].Domain), Color.white, $"Группа · {units.Length} ед.", "Команды отдаются всем выделенным", null, UiKit.Accent);
            stack.Section("СОСТАВ");
            foreach (var u in units)
            {
                var (_, v) = stack.Pair(u.Name);
                stack.Updaters.Add(() => v.text = u.IsAlive ? $"{u.HeadingDeg:000}° {Measure.ToKts(u.SpeedMps),3:0} уз {u.HealthFraction * 100,4:0}%" : "");
            }
            stack.Space(8);
            Controls();
        }

        // ---------- Контакт ----------
        void BuildContact(Contact c)
        {
            var rel = c.ShownRelation;
            var color = SymbolFactory.RelationColor(rel);
            string sub = c.ClassGuess != null ? $"{rel.Ru()} · {c.ClassGuess}" : rel.Ru();
            Header(SymbolFactory.Get(rel, c.DomainKnown ? c.Domain : Domain.Surface), Color.white, c.DisplayName, sub, rel.Ru(), color);

            var tiles = stack.Tiles("КУРС", "СКОРОСТЬ", "ВЫСОТА");
            var err = stack.Pair("Ошибка места");
            var src = stack.Pair("Источник");
            var age = stack.Pair("Обновлено");
            stack.Section("ОТНОСИТЕЛЬНО СВОИХ СИЛ");
            var rel1 = stack.Line(14);
            var rel2 = stack.Line(14, UiKit.Dim);
            stack.Space(6);
            stack.Line(12, UiKit.Faint, FontKind.Regular, "Выделите свои силы и нажмите ПКМ по цели — атака.");

            stack.Updaters.Add(() =>
            {
                bool track = c.RadarTrack;
                tiles[0].text = track ? $"{c.CourseDeg:000}°" : "—";
                tiles[1].text = track ? $"{Measure.ToKts(c.SpeedMps):0} <size=12>уз</size>" : "—";
                tiles[2].text = c.DomainKnown && (c.Domain == Domain.Air || c.Domain == Domain.Missile)
                    ? $"{Math.Round(c.AltM / 100) * 100:0} <size=12>м</size>" : "—";
                err.value.text = Measure.Distance(c.ErrorM);
                src.value.text = c.Lost ? UiKit.Paint("ПОТЕРЯН", UiKit.Warn) : track ? "РЛС-сопровождение" : "пеленг СРТР";
                age.value.text = $"{ctx.World.Time - c.LastSeen:0} с назад";
                var own = ctx.NearestOwn(c.Position, out double d);
                if (own == null) { rel1.text = rel2.text = ""; return; }
                rel1.text = $"Пеленг {Geo.Bearing(own.Position, c.Position):000}° · дальность {Measure.Distance(d)}";
                rel2.text = $"от «{own.Name}»";
            });
        }
    }
}
