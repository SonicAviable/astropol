using NavalCommand.Core;
using NavalCommand.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NavalCommand.UI
{
    /// <summary>Нижняя строка: координаты курсора, пеленг/дальность от выделенной единицы, линейка масштаба.</summary>
    public sealed class StatusBar
    {
        static readonly double[] Nice = { 1, 2, 5, 10, 20, 25, 50, 100, 200, 250, 500, 1000, 2000, 5000 };
        readonly HudContext ctx;
        readonly Canvas canvas;
        readonly Text coords, measure, hint, scaleText;
        readonly RectTransform scaleLine;

        public StatusBar(HudContext ctx, Transform root, Canvas canvas)
        {
            this.ctx = ctx;
            this.canvas = canvas;
            var bar = UiKit.Rect(root, "Status", UiKit.BottomLeft, UiKit.BottomRight, UiKit.BottomCenter, Vector2.zero, new Vector2(0, 30));
            UiKit.AddImage(bar, UiKit.DeepBg, false, true);
            UiKit.AddImage(UiKit.Rect(bar, "Rule", UiKit.TopLeft, UiKit.TopRight, UiKit.TopCenter, Vector2.zero, new Vector2(0, 1)), UiKit.Line);
            coords = UiKit.Text(bar, "Coords", UiKit.MidLeft, new Vector2(14, 0), new Vector2(330, 24), 13, TextAnchor.MiddleLeft, UiKit.TextColor, FontKind.Mono);
            measure = UiKit.Text(bar, "Measure", UiKit.MidLeft, new Vector2(360, 0), new Vector2(620, 24), 13, TextAnchor.MiddleLeft, UiKit.Accent, FontKind.Mono);
            hint = UiKit.Text(bar, "Hint", UiKit.MidRight, new Vector2(-14, 0), new Vector2(640, 24), 13, TextAnchor.MiddleRight, UiKit.Dim);

            var scale = UiKit.At(root, "Scale", UiKit.BottomCenter, new Vector2(0, 40), new Vector2(400, 30));
            scaleText = UiKit.AddText(UiKit.Strip(scale, "Text", 0, 16), 12, TextAnchor.MiddleCenter, UiKit.Dim, FontKind.Mono);
            scaleLine = UiKit.At(scale, "Line", UiKit.BottomCenter, new Vector2(0, 6), new Vector2(100, 2));
            UiKit.AddImage(scaleLine, UiKit.Dim);
            UiKit.AddImage(UiKit.At(scaleLine, "L", UiKit.MidLeft, Vector2.zero, new Vector2(2, 8)), UiKit.Dim);
            UiKit.AddImage(UiKit.At(scaleLine, "R", UiKit.MidRight, Vector2.zero, new Vector2(2, 8)), UiKit.Dim);
        }

        public void Update()
        {
            var cam = ctx.Camera;
            var mouse = Mouse.current;
            Vector2 mp = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            var g = MapProjection.ToGeo(cam.ScreenToWorldPoint(new Vector3(mp.x, mp.y, 0f)));
            coords.text = Geo.FormatLatLon(g);

            var sel = ctx.Selection.Units;
            measure.text = sel.Count > 0 && sel[0].IsAlive
                ? $"от «{sel[0].Name}»:  {Geo.Bearing(sel[0].Position, g):000}°  ·  {Measure.Distance(Geo.Distance(sel[0].Position, g))}"
                : "";
            hint.text = (ctx.Overlay.ObserverMode ? UiKit.Paint("РЕЖИМ НАБЛЮДАТЕЛЯ   ·   ", UiKit.Warn) : "") + "F1 — справка по управлению";

            // Линейка масштаба на широте центра экрана
            float wpp = 2f * cam.orthographicSize / Mathf.Max(1, Screen.height);
            var center = MapProjection.ToGeo(cam.transform.position);
            double metersPerUnitUi = canvas.scaleFactor * wpp * MapProjection.MetersPerUnit(center.Lat);
            double target = 220 * metersPerUnitUi / 1000.0, km = Nice[0];
            foreach (var n in Nice) if (n <= target) km = n;
            scaleLine.sizeDelta = new Vector2((float)(km * 1000.0 / metersPerUnitUi), 2);
            scaleText.text = $"{km:0} км";
        }
    }

    /// <summary>Всплывающая подсказка над отметкой под курсором.</summary>
    public sealed class Tooltip
    {
        readonly HudContext ctx;
        readonly RectTransform root, panel;
        readonly Text title, line1, line2;

        public Tooltip(HudContext ctx, RectTransform canvasRoot)
        {
            this.ctx = ctx;
            root = canvasRoot;
            panel = UiKit.Rect(canvasRoot, "Tooltip", UiKit.BottomLeft, UiKit.BottomLeft, UiKit.TopLeft, Vector2.zero, new Vector2(290, 72));
            UiKit.Panel(panel, false, UiKit.DeepBg);
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            title = UiKit.AddText(UiKit.Strip(panel, "Title", 7, 20, 12, 12), 15, TextAnchor.MiddleLeft, UiKit.TextColor, FontKind.Bold);
            line1 = UiKit.AddText(UiKit.Strip(panel, "L1", 28, 18, 12, 12), 13, TextAnchor.MiddleLeft, UiKit.Dim);
            line2 = UiKit.AddText(UiKit.Strip(panel, "L2", 47, 18, 12, 12), 12, TextAnchor.MiddleLeft, UiKit.TextColor, FontKind.Mono);
            panel.gameObject.SetActive(false);
        }

        public void Update(bool blocked)
        {
            var mouse = Mouse.current;
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            var v = blocked || overUi || mouse == null ? null : ctx.Overlay.Pick(mouse.position.ReadValue());
            panel.gameObject.SetActive(v != null);
            if (v == null) return;

            if (v.Unit != null)
            {
                var u = v.Unit;
                title.text = u.Name;
                line1.text = $"{u.Class.TypeName} · {u.Class.Nation}";
                line2.text = $"{u.HeadingDeg:000}°  {Measure.ToKts(u.SpeedMps):0} уз" + (u.Domain == Domain.Air || u.Domain == Domain.Missile ? $"  {u.AltM:0} м" : "");
            }
            else if (v.Contact != null)
            {
                var c = v.Contact;
                title.text = c.DisplayName;
                line1.text = UiKit.Paint(c.ShownRelation.Ru(), View.SymbolFactory.RelationColor(c.ShownRelation)) + (c.ClassGuess != null ? " · " + c.ClassGuess : "");
                line2.text = c.RadarTrack ? $"{c.CourseDeg:000}°  {Measure.ToKts(c.SpeedMps):0} уз  ±{Measure.Distance(c.ErrorM)}" : $"пеленг СРТР  ±{Measure.Distance(c.ErrorM)}";
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, mouse.position.ReadValue(), null, out var local);
            var size = root.rect.size;
            var p = local + size * 0.5f + new Vector2(20f, -16f);
            p.x = Mathf.Min(p.x, size.x - panel.sizeDelta.x - 8f);
            p.y = Mathf.Max(p.y, panel.sizeDelta.y + 40f);
            panel.anchoredPosition = p;
        }
    }
}
