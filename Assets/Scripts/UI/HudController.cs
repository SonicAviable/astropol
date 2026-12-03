using System;
using System.Collections.Generic;
using System.Text;
using NavalCommand.Core;
using NavalCommand.Sim;
using NavalCommand.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NavalCommand.UI
{
    /// <summary>Интерфейс командного пункта: время и темп, режим огня, карточка объекта, журнал, строка состояния, брифинг.</summary>
    public sealed class HudController : MonoBehaviour
    {
        SimWorld world;
        SelectionState selection;
        MapOverlay overlay;
        Camera cam;

        Text timeText, scoreText, wcsText, pauseText, infoText, logText, statusText, radarText;
        GameObject infoPanel, unitControls, modal;
        Text modalTitle, modalBody, modalButtonText;
        Action modalAction;
        readonly List<Button> speedButtons = new();
        readonly StringBuilder sb = new();
        bool logDirty = true, resultShown;
        float infoTimer;

        public bool ModalOpen => modal != null && modal.activeSelf;

        public void Init(SimWorld w, Camera c, SelectionState s, MapOverlay o)
        {
            world = w;
            cam = c;
            selection = s;
            overlay = o;
            EnsureEventSystem();

            var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var root = canvasGo.transform;

            BuildTopBar(root);
            BuildInfoPanel(root);
            BuildLog(root);
            BuildStatusBar(root);
            BuildModal(root);

            world.Log.Added += _ => logDirty = true;
            selection.Changed += () => infoTimer = 0f;
            ShowModal(world.Name, world.Briefing, "К БОЮ", () => world.Clock.SetSpeed(1));
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        // ---------------- Построение ----------------

        void BuildTopBar(Transform root)
        {
            var bar = UiKit.Panel(root, "TopBar", UiKit.TopLeft, UiKit.TopRight, UiKit.TopCenter, Vector2.zero, new Vector2(0, 46), UiKit.BarColor, false).transform;
            UiKit.Text(bar, "Title", UiKit.BottomLeft, UiKit.TopLeft, UiKit.MidLeft, new Vector2(18, 0), new Vector2(420, 0), 18, TextAnchor.MiddleLeft, UiKit.Accent)
                .text = $"<b>NAVAL COMMAND</b>   <color=#5d7383>|</color>   {world.Name}";

            timeText = UiKit.Text(bar, "Time", UiKit.BottomCenter, UiKit.TopCenter, UiKit.MidRight, new Vector2(-200, 0), new Vector2(280, 0), 18, TextAnchor.MiddleRight);
            for (int i = 0; i < GameClock.Speeds.Length; i++)
            {
                int idx = i;
                speedButtons.Add(UiKit.Button(bar, "Speed" + i, UiKit.Center, UiKit.Center, UiKit.MidLeft, new Vector2(-185 + i * 54, 0), new Vector2(50, 30),
                                              GameClock.Labels[i], () => world.Clock.SetSpeed(idx), out _));
            }

            UiKit.Button(bar, "Wcs", UiKit.MidRight, UiKit.MidRight, UiKit.MidRight, new Vector2(-210, 0), new Vector2(260, 30),
                                     "", () => PlayerCommands.CycleWcs(world), out wcsText, 15);
            scoreText = UiKit.Text(bar, "Score", UiKit.BottomRight, UiKit.TopRight, UiKit.MidRight, new Vector2(-18, 0), new Vector2(180, 0), 16, TextAnchor.MiddleRight);

            pauseText = UiKit.Text(root, "Pause", UiKit.TopCenter, UiKit.TopCenter, UiKit.TopCenter, new Vector2(0, -56), new Vector2(600, 30), 17, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.35f));
            pauseText.text = "<b>ПАУЗА</b>  ·  Пробел — продолжить";
        }

        void BuildInfoPanel(Transform root)
        {
            infoPanel = UiKit.Panel(root, "Info", UiKit.TopLeft, UiKit.TopLeft, UiKit.TopLeft, new Vector2(12, -58), new Vector2(370, 500)).gameObject;
            var t = infoPanel.transform;
            infoText = UiKit.Text(t, "Body", UiKit.TopLeft, UiKit.TopRight, UiKit.TopCenter, new Vector2(0, -12), new Vector2(-28, 390), 14, TextAnchor.UpperLeft);
            infoText.lineSpacing = 1.1f;

            unitControls = UiKit.Rect(t, "Controls", UiKit.BottomLeft, UiKit.BottomRight, UiKit.BottomCenter, new Vector2(0, 12), new Vector2(-28, 76)).gameObject;
            var c = unitControls.transform;
            UiKit.Button(c, "Radar", UiKit.TopLeft, UiKit.TopLeft, UiKit.TopLeft, Vector2.zero, new Vector2(165, 32), "", () => PlayerCommands.ToggleRadar(world, selection.Units), out radarText, 13);
            UiKit.Button(c, "Clear", UiKit.TopRight, UiKit.TopRight, UiKit.TopRight, Vector2.zero, new Vector2(165, 32), "Сбросить маршрут", () => PlayerCommands.ClearRoute(selection.Units), out _, 13);
            UiKit.Button(c, "Stop", UiKit.BottomLeft, UiKit.BottomLeft, UiKit.BottomLeft, Vector2.zero, new Vector2(106, 32), "Малый ход", () => PlayerCommands.SetThrottle(selection.Units, Throttle.Stop), out _, 13);
            UiKit.Button(c, "Cruise", UiKit.BottomCenter, UiKit.BottomCenter, UiKit.BottomCenter, Vector2.zero, new Vector2(106, 32), "Экономич.", () => PlayerCommands.SetThrottle(selection.Units, Throttle.Cruise), out _, 13);
            UiKit.Button(c, "Flank", UiKit.BottomRight, UiKit.BottomRight, UiKit.BottomRight, Vector2.zero, new Vector2(106, 32), "Полный", () => PlayerCommands.SetThrottle(selection.Units, Throttle.Flank), out _, 13);
        }

        void BuildLog(Transform root)
        {
            var p = UiKit.Panel(root, "Log", UiKit.BottomRight, UiKit.BottomRight, UiKit.BottomRight, new Vector2(-12, 40), new Vector2(640, 250)).transform;
            UiKit.Text(p, "Header", UiKit.TopLeft, UiKit.TopRight, UiKit.TopCenter, new Vector2(0, -8), new Vector2(-28, 20), 13, TextAnchor.MiddleLeft, UiKit.DimText)
                .text = "<b>ЖУРНАЛ СОБЫТИЙ</b>";
            logText = UiKit.Text(p, "Entries", Vector2.zero, Vector2.one, UiKit.TopCenter, new Vector2(0, -32), new Vector2(-28, -42), 13, TextAnchor.UpperLeft);
        }

        void BuildStatusBar(Transform root)
        {
            var bar = UiKit.Panel(root, "StatusBar", UiKit.BottomLeft, UiKit.BottomRight, UiKit.BottomCenter, Vector2.zero, new Vector2(0, 30), UiKit.BarColor, false).transform;
            statusText = UiKit.Text(bar, "Status", UiKit.BottomLeft, UiKit.TopLeft, UiKit.MidLeft, new Vector2(16, 0), new Vector2(700, 0), 13, TextAnchor.MiddleLeft);
            UiKit.Text(bar, "Hints", UiKit.BottomRight, UiKit.TopRight, UiKit.MidRight, new Vector2(-16, 0), new Vector2(1180, 0), 12, TextAnchor.MiddleRight, UiKit.DimText).text =
                "ЛКМ выбор/рамка · ПКМ курс или атака · Shift добавить · колесо масштаб · ПКМ/СКМ тянуть — сдвиг · Пробел пауза · 1–7 темп · F огонь · R РЛС · Del сброс · Tab следующий · H к выбранному · L подписи";
        }

        void BuildModal(Transform root)
        {
            var dim = UiKit.Rect(root, "Modal", Vector2.zero, Vector2.one, UiKit.Center, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            modal = dim.gameObject;
            var p = UiKit.Panel(dim, "Window", UiKit.Center, UiKit.Center, UiKit.Center, Vector2.zero, new Vector2(780, 540)).transform;
            modalTitle = UiKit.Text(p, "Title", UiKit.TopLeft, UiKit.TopRight, UiKit.TopCenter, new Vector2(0, -22), new Vector2(-60, 40), 26, TextAnchor.MiddleLeft, UiKit.Accent);
            modalBody = UiKit.Text(p, "Body", Vector2.zero, Vector2.one, UiKit.TopCenter, new Vector2(0, -78), new Vector2(-60, -160), 17, TextAnchor.UpperLeft);
            modalBody.lineSpacing = 1.15f;
            var b = UiKit.Button(p, "Ok", UiKit.BottomCenter, UiKit.BottomCenter, UiKit.BottomCenter, new Vector2(0, 26), new Vector2(240, 46), "", CloseModal, out modalButtonText, 18);
            UiKit.Tint(b, UiKit.ButtonActive);
            modal.SetActive(false);
        }

        public void ShowModal(string title, string body, string button, Action onClose)
        {
            modalTitle.text = $"<b>{title}</b>";
            modalBody.text = body;
            modalButtonText.text = $"<b>{button}</b>";
            modalAction = onClose;
            modal.SetActive(true);
        }

        public void CloseModal()
        {
            if (!ModalOpen) return;
            modal.SetActive(false);
            var a = modalAction;
            modalAction = null;
            a?.Invoke();
        }

        // ---------------- Обновление ----------------

        void Update()
        {
            if (world == null) return;
            selection.Prune();
            var clock = world.Clock;
            timeText.text = clock.NowUtc.ToString("dd.MM.yyyy   HH:mm:ss") + " Z";
            for (int i = 0; i < speedButtons.Count; i++) UiKit.Tint(speedButtons[i], i == clock.SpeedIndex ? UiKit.ButtonActive : UiKit.ButtonColor);
            pauseText.enabled = clock.Paused && !ModalOpen;

            var p = world.Player;
            wcsText.text = $"<b>ОГОНЬ: {p.Wcs.Ru()}</b>";
            wcsText.color = p.Wcs switch
            {
                WeaponControl.Hold => new Color(0.6f, 0.85f, 0.6f),
                WeaponControl.Tight => new Color(1f, 0.85f, 0.4f),
                _ => new Color(1f, 0.45f, 0.4f)
            };
            scoreText.text = ScoreLine();

            if (logDirty) RebuildLog();
            if ((infoTimer -= Time.unscaledDeltaTime) <= 0f) { infoTimer = 0.2f; RebuildInfo(); }
            UpdateStatus();

            if (world.Result != null && !resultShown)
            {
                resultShown = true;
                ShowModal("Итог", $"{world.Result}\n\n{ScoreLine()}\n\nМожно продолжить наблюдение за обстановкой.", "ПРОДОЛЖИТЬ", null);
            }
        }

        string ScoreLine()
        {
            sb.Clear();
            for (int i = 0; i < world.Sides.Count; i++)
            {
                var s = world.Sides[i];
                if (i > 0) sb.Append("  :  ");
                sb.Append("<color=").Append(UiKit.Hex(s.Color)).Append('>').Append(s.Score).Append("</color>");
            }
            return "Счёт  " + sb;
        }

        void RebuildLog()
        {
            logDirty = false;
            sb.Clear();
            var e = world.Log.Entries;
            for (int i = e.Count - 1; i >= Mathf.Max(0, e.Count - 11); i--)
            {
                var x = e[i];
                sb.Append("<color=#62788a>").Append(world.Clock.StartUtc.AddSeconds(x.Time).ToString("HH:mm:ss")).Append("</color>  ")
                  .Append("<color=").Append(SeverityColor(x.Severity)).Append('>').Append(x.Text).Append("</color>\n");
            }
            logText.text = sb.ToString();
        }

        static string SeverityColor(Severity s) => s switch
        {
            Severity.Contact => "#f2d16b",
            Severity.Warning => "#ff9a3c",
            Severity.Combat => "#ffbf80",
            Severity.Loss => "#ff6a5c",
            Severity.Kill => "#7be08a",
            _ => "#b9c8d4"
        };

        void RebuildInfo()
        {
            sb.Clear();
            var units = selection.Units;
            if (units.Count == 1) UnitInfo(units[0]);
            else if (units.Count > 1)
            {
                sb.Append("<size=18><b>Группа: ").Append(units.Count).Append(" ед.</b></size>\n\n");
                foreach (var u in units) sb.Append("• ").Append(u.Name).Append(" <color=#7f93a3>— ").Append(u.Class.TypeName).Append("</color>\n");
            }
            else if (selection.Contact != null) ContactInfo(selection.Contact);

            bool any = sb.Length > 0;
            infoPanel.SetActive(any);
            unitControls.SetActive(units.Count > 0);
            infoText.text = sb.ToString();
            if (units.Count > 0) radarText.text = units[0].RadarActive ? "РЛС: <b>ИЗЛУЧЕНИЕ</b>" : "РЛС: <b>МОЛЧАНИЕ</b>";
        }

        void UnitInfo(Unit u)
        {
            sb.Append("<size=19><b>").Append(u.Name).Append("</b></size>\n");
            sb.Append("<color=#8fa3b3>").Append(u.Class.Name).Append("</color>\n\n");
            sb.Append($"Курс <b>{u.HeadingDeg:000}°</b>    Скорость <b>{Measure.ToKts(u.SpeedMps):0} уз</b>");
            if (u.Domain == Domain.Air) sb.Append($"    Высота <b>{u.AltM:0} м</b>");
            sb.Append('\n');
            sb.Append("Боеспособность ").Append(Bar(u.HealthFraction)).Append($" {u.HealthFraction * 100:0}%\n");
            sb.Append("<color=#8fa3b3>").Append(Geo.FormatLatLon(u.Position)).Append("</color>\n\n");

            Section("ДАТЧИКИ");
            foreach (var s in u.Sensors)
            {
                string state = s.Def.Kind == SensorKind.Esm ? "<color=#8fa3b3>пассивный</color>" : u.RadarActive ? "<color=#7be08a>излучает</color>" : "<color=#f2d16b>выключен</color>";
                sb.Append("  ").Append(s.Def.Name).Append(" — ").Append(state).Append($"  <color=#8fa3b3>{s.Def.RangeM / 1000:0} км</color>\n");
            }
            if (u.Mounts.Length > 0)
            {
                Section("ВООРУЖЕНИЕ");
                foreach (var m in u.Mounts)
                {
                    string col = m.Rounds == 0 ? "#ff6a5c" : m.Rounds * 4 <= m.Def.Rounds ? "#f2d16b" : "#d6e8f5";
                    sb.Append("  ").Append(m.Weapon.ShortName).Append($"  <color={col}><b>{m.Rounds}</b>/{m.Def.Rounds}</color>");
                    sb.Append($"  <color=#8fa3b3>{Measure.Distance(m.Weapon.RangeM)}</color>\n");
                }
            }
            Section("ЗАДАЧА");
            sb.Append("  ").Append(Task(u)).Append('\n');
        }

        string Task(Unit u)
        {
            if (u.Rtb) return "Возврат на базу";
            if (u.InterceptContact != null) return $"Перехват: {u.InterceptContact.DisplayName}, {Measure.Distance(Geo.Distance(u.Position, u.InterceptContact.Position))}";
            if (u.Waypoints.Count > 0)
                return $"{(u.LoopWaypoints ? "Патрулирование" : "Маршрут")}: {u.Waypoints.Count} тчк, до следующей {Measure.Distance(Geo.Distance(u.Position, u.Waypoints[0]))}";
            return u.Domain == Domain.Air ? "Барражирование" : "Следует прежним курсом";
        }

        void ContactInfo(Contact c)
        {
            var rel = c.ShownRelation;
            sb.Append("<size=19><b>").Append(c.DisplayName).Append("</b></size>\n");
            sb.Append("<color=").Append(UiKit.Hex(SymbolFactory.RelationColor(rel))).Append('>').Append(rel.Ru()).Append("</color>");
            if (c.Lost) sb.Append("  <color=#ff9a3c>(потерян)</color>");
            sb.Append("\n\n");
            sb.Append("Тип: ").Append(c.ClassGuess ?? "не классифицирован").Append('\n');
            sb.Append("Источник: ").Append(c.RadarTrack ? "радиолокационное сопровождение" : "пеленг СРТР").Append('\n');
            if (c.RadarTrack) sb.Append($"Курс {c.CourseDeg:000}°   Скорость {Measure.ToKts(c.SpeedMps):0} уз\n");
            if (c.DomainKnown && (c.Domain == Domain.Air || c.Domain == Domain.Missile)) sb.Append($"Высота ≈ {Math.Round(c.AltM / 100) * 100:0} м\n");
            sb.Append("Ошибка места: ").Append(Measure.Distance(c.ErrorM)).Append('\n');
            sb.Append($"Обновлено: {world.Time - c.LastSeen:0} с назад\n");

            Unit near = null;
            double best = double.MaxValue;
            foreach (var u in world.Units)
            {
                if (!u.IsAlive || u.Side != world.Player || u.Domain == Domain.Missile) continue;
                double d = Geo.Distance(u.Position, c.Position);
                if (d < best) { best = d; near = u; }
            }
            if (near != null)
                sb.Append($"\nОт «{near.Name}»: пеленг {Geo.Bearing(near.Position, c.Position):000}°, {Measure.Distance(best)}\n");
            sb.Append("\n<color=#8fa3b3>Выделите свои силы и нажмите ПКМ по цели — атака.</color>");
        }

        void Section(string title) => sb.Append("\n<color=").Append(UiKit.Hex(UiKit.Accent)).Append("><b>").Append(title).Append("</b></color>\n");

        static string Bar(float f)
        {
            int n = Mathf.RoundToInt(f * 10);
            string col = f > 0.6f ? "#7be08a" : f > 0.3f ? "#f2d16b" : "#ff6a5c";
            return $"<color={col}>{new string('■', n)}</color><color=#33424e>{new string('■', 10 - n)}</color>";
        }

        void UpdateStatus()
        {
            var mouse = Mouse.current;
            Vector2 mp = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            var wp = cam.ScreenToWorldPoint(new Vector3(mp.x, mp.y, 0f));
            var g = MapProjection.ToGeo(wp);
            double kmPer100 = 100.0 * 2.0 * cam.orthographicSize / Mathf.Max(1, Screen.height) * MapProjection.MetersPerUnit(g.Lat) / 1000.0;
            statusText.text = $"{Geo.FormatLatLon(g)}      100 пикс ≈ {kmPer100:0.#} км" +
                              (overlay.ObserverMode ? "      <color=#ffcc55><b>РЕЖИМ НАБЛЮДАТЕЛЯ</b></color>" : "");
        }
    }
}
