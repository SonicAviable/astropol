using NavalCommand.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace NavalCommand.UI
{
    /// <summary>Журнал событий: последние записи сверху, цветная метка важности.</summary>
    public sealed class LogPanel
    {
        const int Rows = 10;
        readonly HudContext ctx;
        readonly Text[] times = new Text[Rows], texts = new Text[Rows];
        readonly Image[] marks = new Image[Rows];
        bool dirty = true;

        public LogPanel(HudContext ctx, Transform root)
        {
            this.ctx = ctx;
            var p = UiKit.At(root, "Log", UiKit.BottomRight, new Vector2(-12, 40), new Vector2(660, 52 + Rows * 22));
            UiKit.Panel(p);
            UiKit.AddText(UiKit.Strip(p, "Header", 10, 20, 16, 16), 13, TextAnchor.MiddleLeft, UiKit.Accent, FontKind.Bold, "ЖУРНАЛ СОБЫТИЙ");
            for (int i = 0; i < Rows; i++)
            {
                var row = UiKit.Strip(p, "Entry" + i, 38 + i * 22, 21, 14, 14);
                marks[i] = UiKit.AddImage(UiKit.At(row, "Mark", UiKit.MidLeft, Vector2.zero, new Vector2(3, 15)), Color.white);
                times[i] = UiKit.AddText(UiKit.At(row, "Time", UiKit.MidLeft, new Vector2(10, 0), new Vector2(68, 20)), 12, TextAnchor.MiddleLeft, UiKit.Faint, FontKind.Mono);
                texts[i] = UiKit.AddText(UiKit.Fill(row, "Text", 82), 14, TextAnchor.MiddleLeft);
            }
            ctx.World.Log.Added += _ => dirty = true;
        }

        public void Update()
        {
            if (!dirty) return;
            dirty = false;
            var e = ctx.World.Log.Entries;
            for (int i = 0; i < Rows; i++)
            {
                int k = e.Count - 1 - i;
                bool on = k >= 0;
                marks[i].enabled = times[i].enabled = texts[i].enabled = on;
                if (!on) continue;
                var x = e[k];
                var c = SeverityColor(x.Severity);
                float fade = i == 0 ? 1f : Mathf.Lerp(0.95f, 0.55f, i / (float)Rows);
                marks[i].color = c;
                times[i].text = ctx.World.Clock.StartUtc.AddSeconds(x.Time).ToString("HH:mm:ss");
                texts[i].text = x.Text;
                texts[i].color = new Color(Mathf.Lerp(UiKit.TextColor.r, c.r, 0.35f), Mathf.Lerp(UiKit.TextColor.g, c.g, 0.35f), Mathf.Lerp(UiKit.TextColor.b, c.b, 0.35f), fade);
            }
        }

        static Color SeverityColor(Severity s) => s switch
        {
            Severity.Contact => UiKit.Warn,
            Severity.Warning => new Color(1f, 0.6f, 0.24f),
            Severity.Combat => new Color(1f, 0.75f, 0.5f),
            Severity.Loss => UiKit.Bad,
            Severity.Kill => UiKit.Good,
            _ => UiKit.Dim
        };
    }
}
