using System.Collections.Generic;
using System.Text;
using NavalCommand.Core;
using NavalCommand.Sim;
using NavalCommand.View;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NavalCommand.UI
{
    /// <summary>Левая колонка: боевой состав (свои силы) и список ближайших контактов.</summary>
    public sealed class ForcesPanel
    {
        const float Width = 320f, RowH = 40f;
        const int ThreatRows = 7;

        readonly HudContext ctx;
        readonly RectTransform panel, content, threatsPanel;
        readonly UiStack stack;
        readonly List<(Unit unit, Button button)> rows = new();
        readonly ThreatRow[] threats = new ThreatRow[ThreatRows];
        readonly List<Contact> sorted = new();
        readonly StringBuilder sig = new();
        string signature;
        float timer;
        Unit lastClicked;
        float lastClickTime;

        sealed class ThreatRow
        {
            public RectTransform Root;
            public Image Icon;
            public Text Name, Info;
            public Contact Contact;
        }

        public ForcesPanel(HudContext ctx, Transform root)
        {
            this.ctx = ctx;
            panel = UiKit.At(root, "Forces", UiKit.TopLeft, new Vector2(12, -66), new Vector2(Width, 100));
            UiKit.Panel(panel);
            content = UiKit.Fill(panel, "Content");
            stack = new UiStack(content, 8f);

            threatsPanel = UiKit.At(root, "Threats", UiKit.TopLeft, new Vector2(12, -300), new Vector2(Width, 60 + ThreatRows * 34));
            UiKit.Panel(threatsPanel);
            UiKit.AddText(UiKit.Strip(threatsPanel, "Header", 10, 20, 14, 14), 13, TextAnchor.MiddleLeft, UiKit.Accent, FontKind.Bold, "КОНТАКТЫ · БЛИЖАЙШИЕ");
            for (int i = 0; i < ThreatRows; i++)
            {
                int idx = i;
                var r = new ThreatRow { Root = UiKit.Strip(threatsPanel, "Threat" + i, 36 + i * 34, 32, 8, 8) };
                UiKit.AddRowButton(r.Root, () => OnThreatClick(idx));
                r.Icon = UiKit.Icon(r.Root, "Icon", UiKit.MidLeft, new Vector2(6, 0), 22, null);
                r.Name = UiKit.AddText(UiKit.Strip(r.Root, "Name", 1, 17, 36, 8), 14, TextAnchor.MiddleLeft, UiKit.TextColor, FontKind.Bold);
                r.Info = UiKit.AddText(UiKit.Strip(r.Root, "Info", 17, 14, 36, 8), 12, TextAnchor.MiddleLeft, UiKit.Dim, FontKind.Mono);
                threats[i] = r;
            }
        }

        public void Update(float dt)
        {
            BuildSignature();
            if (signature != sig.ToString()) { signature = sig.ToString(); Rebuild(); timer = 0f; }
            if ((timer -= dt) > 0f) return;
            timer = 0.25f;
            stack.Refresh();
            foreach (var (unit, button) in rows)
                UiKit.Tint(button, ctx.Selection.Contains(unit) ? UiKit.AccentSoft : new Color(1, 1, 1, 0));
            UpdateThreats();
        }

        void BuildSignature()
        {
            sig.Clear();
            sig.Append(ctx.Player.Index).Append('|');
            foreach (var u in ctx.World.Units)
                if (u.IsAlive && u.Side == ctx.Player && u.Domain != Domain.Missile) sig.Append(u.Id).Append(',');
        }

        void Rebuild()
        {
            stack.Clear();
            rows.Clear();
            int count = 0;
            foreach (var u in ctx.World.Units) if (u.IsAlive && u.Side == ctx.Player && u.Domain != Domain.Missile) count++;

            var head = stack.Row(24, "Header");
            UiKit.AddText(UiKit.Fill(head, "Title", 6), 13, TextAnchor.MiddleLeft, UiKit.Accent, FontKind.Bold, "БОЕВОЙ СОСТАВ");
            UiKit.AddText(UiKit.Fill(head, "Count", 0, 6), 13, TextAnchor.MiddleRight, UiKit.Dim, FontKind.Mono, $"{count} ед.");

            Group("КОРАБЛИ", Domain.Surface);
            Group("АВИАЦИЯ", Domain.Air);
            panel.sizeDelta = new Vector2(Width, stack.Height);
            threatsPanel.anchoredPosition = new Vector2(12, -66 - stack.Height - 10);
        }

        void Group(string title, Domain domain)
        {
            bool any = false;
            foreach (var u in ctx.World.Units)
            {
                if (!u.IsAlive || u.Side != ctx.Player || u.Domain != domain) continue;
                if (!any) { any = true; stack.Space(4); stack.Line(11, UiKit.Faint, FontKind.Bold, "   " + title, 18); }
                AddRow(u);
            }
        }

        void AddRow(Unit u)
        {
            var row = stack.Row(RowH, "Unit");
            var button = UiKit.AddRowButton(row, () => OnUnitClick(u));
            rows.Add((u, button));
            UiKit.Icon(row, "Icon", UiKit.MidLeft, new Vector2(6, 0), 24, SymbolFactory.Get(Relation.Friendly, u.Domain));
            UiKit.AddText(UiKit.Strip(row, "Name", 3, 19, 38, 64), 15, TextAnchor.MiddleLeft, UiKit.TextColor, FontKind.Bold, u.Name);
            var info = UiKit.AddText(UiKit.Strip(row, "Info", 21, 15, 38, 8), 12, TextAnchor.MiddleLeft, UiKit.Dim, FontKind.Regular);
            var bar = new ProgressBar(UiKit.At(row, "Health", UiKit.TopRight, new Vector2(-8, -10), new Vector2(50, 4)));
            stack.Updaters.Add(() =>
            {
                if (!u.IsAlive) return;
                string state = u.RadarActive ? "" : UiKit.Paint("  ·  МОЛЧАНИЕ", UiKit.Warn);
                info.text = $"{u.Class.TypeName}  ·  {u.HeadingDeg:000}°  {Measure.ToKts(u.SpeedMps):0} уз  ·  {HudContext.Task(u)}{state}";
                bar.Set(u.HealthFraction, ProgressBar.HealthColor(u.HealthFraction));
            });
        }

        void OnUnitClick(Unit u)
        {
            bool additive = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            ctx.Selection.Select(u, additive);
            if (lastClicked == u && Time.unscaledTime - lastClickTime < 0.35f) ctx.Focus(u.Position); // двойной щелчок — к единице
            lastClicked = u;
            lastClickTime = Time.unscaledTime;
        }

        void UpdateThreats()
        {
            sorted.Clear();
            foreach (var c in ctx.Player.Contacts.Values)
                if (c.DomainKnown && c.Target.Class.Detectable) sorted.Add(c);
            var distance = new Dictionary<Contact, double>();
            foreach (var c in sorted) { ctx.NearestOwn(c.Position, out double d); distance[c] = d; }
            sorted.Sort((a, b) =>
            {
                int pa = a.Domain == Domain.Missile ? 0 : 1, pb = b.Domain == Domain.Missile ? 0 : 1; // ракеты — наверх
                return pa != pb ? pa.CompareTo(pb) : distance[a].CompareTo(distance[b]);
            });

            for (int i = 0; i < ThreatRows; i++)
            {
                var r = threats[i];
                bool on = i < sorted.Count;
                r.Root.gameObject.SetActive(on);
                if (!on) { r.Contact = null; continue; }
                var c = sorted[i];
                r.Contact = c;
                r.Icon.sprite = SymbolFactory.Get(c.ShownRelation, c.Domain);
                r.Icon.color = c.Lost ? new Color(1, 1, 1, 0.4f) : Color.white;
                r.Name.text = c.DisplayName;
                r.Name.color = c.Lost ? UiKit.Faint : ctx.Selection.Contact == c ? UiKit.Accent : UiKit.TextColor;
                var own = ctx.NearestOwn(c.Position, out double d);
                r.Info.text = own == null ? "" : $"{Geo.Bearing(own.Position, c.Position):000}°  {Measure.Distance(d),8}  {(c.RadarTrack ? "РЛС" : "СРТР")}";
            }
            int shown = Mathf.Min(sorted.Count, ThreatRows);
            threatsPanel.gameObject.SetActive(shown > 0);
            threatsPanel.sizeDelta = new Vector2(Width, 44 + shown * 34);
        }

        void OnThreatClick(int index)
        {
            var c = threats[index].Contact;
            if (c == null) return;
            if (ctx.Selection.Units.Count > 0 && Keyboard.current != null && Keyboard.current.ctrlKey.isPressed)
            {
                PlayerCommands.Attack(ctx.World, ctx.Selection.Units, c); // Ctrl+щелчок — атаковать выделенными
                return;
            }
            ctx.Selection.SelectContact(c);
            ctx.Focus(c.Position);
        }
    }
}
