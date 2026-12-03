using System;
using System.Collections.Generic;
using NavalCommand.Core;
using NavalCommand.Input;
using NavalCommand.Sim;
using NavalCommand.View;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NavalCommand.UI
{
    /// <summary>Общие ссылки для частей интерфейса.</summary>
    public sealed class HudContext
    {
        public SimWorld World;
        public SelectionState Selection;
        public MapOverlay Overlay;
        public Camera Camera;
        public MapCameraController CameraController;

        public Side Player => World.Player;

        public void Focus(GeoPoint p) => CameraController.CenterOn(MapProjection.ToWorld(p));

        /// <summary>Своя единица, ближайшая к точке (для пеленга и дальности).</summary>
        public Unit NearestOwn(GeoPoint p, out double dist)
        {
            Unit best = null;
            dist = double.MaxValue;
            foreach (var u in World.Units)
            {
                if (!u.IsAlive || u.Side != Player || u.Domain == Domain.Missile) continue;
                double d = Geo.Distance(u.Position, p);
                if (d < dist) { dist = d; best = u; }
            }
            return best;
        }

        public static string Task(Unit u)
        {
            if (u.Rtb) return "возврат на базу";
            if (u.InterceptContact != null) return "перехват " + u.InterceptContact.DisplayName;
            if (u.Waypoints.Count > 0) return u.LoopWaypoints ? "патрулирование" : "по маршруту";
            return u.Domain == Domain.Air ? "барражирование" : "прежним курсом";
        }
    }

    /// <summary>Вертикальная раскладка с регистрацией обновлений: строим один раз, значения обновляем делегатами.</summary>
    public sealed class UiStack
    {
        readonly RectTransform root;
        readonly float pad;
        float y;
        public readonly List<Action> Updaters = new();

        public UiStack(RectTransform root, float pad = 14f) { this.root = root; this.pad = pad; y = 12f; }

        public float Height => y + 12f;

        public void Clear()
        {
            foreach (Transform c in root) UnityEngine.Object.Destroy(c.gameObject);
            Updaters.Clear();
            y = 12f;
        }

        public void Refresh() { foreach (var a in Updaters) a(); }
        public void Space(float h) => y += h;

        public RectTransform Row(float h, string name = "Row")
        {
            var rt = UiKit.Strip(root, name, y, h, pad, pad);
            y += h;
            return rt;
        }

        public Text Line(int size, Color? color = null, FontKind kind = FontKind.Regular, string text = null, float h = -1f) =>
            UiKit.AddText(Row(h < 0 ? size + 9 : h), size, TextAnchor.MiddleLeft, color, kind, text);

        public void Section(string title)
        {
            Space(10);
            var rt = Row(20, "Section");
            UiKit.AddText(UiKit.Fill(rt, "Title"), 12, TextAnchor.MiddleLeft, UiKit.Accent, FontKind.Bold, title);
            UiKit.AddImage(UiKit.Rect(rt, "Rule", UiKit.BottomLeft, UiKit.BottomRight, UiKit.BottomCenter, Vector2.zero, new Vector2(0, 1)), UiKit.Line);
            Space(5);
        }

        /// <summary>Ряд «плиток»: подпись сверху, крупное значение снизу.</summary>
        public Text[] Tiles(params string[] labels)
        {
            var row = Row(52, "Tiles");
            Space(6);
            int n = labels.Length;
            var values = new Text[n];
            for (int i = 0; i < n; i++)
            {
                var t = UiKit.Rect(row, "Tile" + i, new Vector2(i / (float)n, 0), new Vector2((i + 1f) / n, 1), UiKit.Center, Vector2.zero, Vector2.zero);
                t.offsetMin = new Vector2(i == 0 ? 0 : 3, 0);
                t.offsetMax = new Vector2(i == n - 1 ? 0 : -3, 0);
                UiKit.AddImage(t, new Color(1f, 1f, 1f, 0.04f), true);
                UiKit.AddText(UiKit.Strip(t, "Label", 5, 14, 9, 4), 11, TextAnchor.MiddleLeft, UiKit.Dim, FontKind.Bold, labels[i]);
                values[i] = UiKit.AddText(UiKit.Strip(t, "Value", 21, 26, 9, 4), 19, TextAnchor.MiddleLeft, UiKit.TextColor, FontKind.MonoBold);
            }
            return values;
        }

        /// <summary>Строка «название … значение» с полосой под ней.</summary>
        public (Text name, Text value, ProgressBar bar) Gauge(string name, float h = 30f)
        {
            var row = Row(h, "Gauge");
            var nameText = UiKit.AddText(UiKit.Strip(row, "Name", 0, 18, 0, 110), 14, TextAnchor.MiddleLeft, UiKit.TextColor, FontKind.Regular, name);
            var value = UiKit.AddText(UiKit.Rect(row, "Value", UiKit.TopRight, UiKit.TopRight, UiKit.TopRight, Vector2.zero, new Vector2(110, 18)),
                                      13, TextAnchor.MiddleRight, UiKit.TextColor, FontKind.Mono);
            var bar = new ProgressBar(UiKit.Rect(row, "Bar", UiKit.BottomLeft, UiKit.BottomRight, UiKit.BottomCenter, new Vector2(0, 4), new Vector2(0, 3)));
            return (nameText, value, bar);
        }

        /// <summary>Строка «название … состояние».</summary>
        public (Text name, Text value) Pair(string name, float h = 22f)
        {
            var row = Row(h, "Pair");
            var n = UiKit.AddText(UiKit.Fill(row, "Name", 0, 140), 14, TextAnchor.MiddleLeft, UiKit.TextColor, FontKind.Regular, name);
            var v = UiKit.AddText(UiKit.Rect(row, "Value", UiKit.MidRight, UiKit.MidRight, UiKit.MidRight, Vector2.zero, new Vector2(140, h)),
                                  13, TextAnchor.MiddleRight, UiKit.Dim, FontKind.Mono);
            return (n, v);
        }

        public Text[] Buttons(float h, params (string caption, UnityAction action)[] items)
        {
            var row = Row(h, "Buttons");
            Space(6);
            int n = items.Length;
            var labels = new Text[n];
            for (int i = 0; i < n; i++)
            {
                var b = UiKit.Rect(row, "Button" + i, new Vector2(i / (float)n, 0), new Vector2((i + 1f) / n, 1), UiKit.Center, Vector2.zero, Vector2.zero);
                b.offsetMin = new Vector2(i == 0 ? 0 : 3, 0);
                b.offsetMax = new Vector2(i == n - 1 ? 0 : -3, 0);
                UiKit.AddButton(b, items[i].caption, items[i].action, out labels[i], 14);
            }
            return labels;
        }
    }
}
