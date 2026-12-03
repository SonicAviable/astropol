using System.Collections.Generic;
using NavalCommand.Core;
using NavalCommand.Sim;
using NavalCommand.View;
using UnityEngine;
using UnityEngine.UI;

namespace NavalCommand.UI
{
    /// <summary>Верхняя панель: эмблема, сценарий, время UTC, темп, режим огня, счёт.</summary>
    public sealed class TopBar
    {
        readonly HudContext ctx;
        readonly Text sub, date, time, wcsText, score;
        readonly Button wcs;
        readonly List<Button> speeds = new();
        int lastSpeed = -1;

        public TopBar(HudContext ctx, Transform root)
        {
            this.ctx = ctx;
            var bar = UiKit.Strip(root, "TopBar", 0, 54);
            UiKit.AddImage(bar, UiKit.DeepBg, false, true);
            UiKit.AddImage(UiKit.Rect(bar, "Rule", UiKit.BottomLeft, UiKit.BottomRight, UiKit.BottomCenter, Vector2.zero, new Vector2(0, 1)), UiKit.Line);

            UiKit.Icon(bar, "Emblem", UiKit.MidLeft, new Vector2(16, 0), 30, SymbolFactory.Get(Relation.Friendly, Domain.Surface)).color = UiKit.Accent;
            UiKit.Text(bar, "Title", UiKit.MidLeft, new Vector2(56, 8), new Vector2(360, 24), 21, TextAnchor.MiddleLeft, UiKit.Accent, FontKind.Bold, "NAVAL COMMAND");
            sub = UiKit.Text(bar, "Sub", UiKit.MidLeft, new Vector2(56, -12), new Vector2(460, 18), 13, TextAnchor.MiddleLeft, UiKit.Dim);

            date = UiKit.Text(bar, "Date", UiKit.Center, new Vector2(-290, 11), new Vector2(200, 16), 11, TextAnchor.MiddleRight, UiKit.Dim, FontKind.Mono);
            time = UiKit.Text(bar, "Time", UiKit.Center, new Vector2(-290, -7), new Vector2(200, 28), 25, TextAnchor.MiddleRight, UiKit.TextColor, FontKind.MonoBold);

            for (int i = 0; i < GameClock.Speeds.Length; i++)
            {
                int idx = i;
                var rt = UiKit.At(bar, "Speed" + i, UiKit.Center, new Vector2(-160 + 23 + i * 48, 0), new Vector2(46, 30));
                speeds.Add(UiKit.AddButton(rt, GameClock.Labels[i], () => ctx.World.Clock.SetSpeed(idx), out _, 13, FontKind.MonoBold));
            }

            wcs = UiKit.AddButton(UiKit.At(bar, "Wcs", UiKit.MidRight, new Vector2(-250, 0), new Vector2(230, 32)), "",
                                  () => PlayerCommands.CycleWcs(ctx.World), out wcsText, 15);
            score = UiKit.Text(bar, "Score", UiKit.MidRight, new Vector2(-16, 0), new Vector2(220, 30), 18, TextAnchor.MiddleRight, UiKit.TextColor, FontKind.MonoBold);
        }

        public void Update()
        {
            var w = ctx.World;
            var clock = w.Clock;
            var now = clock.NowUtc;
            date.text = now.ToString("dd.MM.yyyy") + "  UTC";
            time.text = now.ToString("HH:mm:ss") + "Z";
            var t = System.TimeSpan.FromSeconds(clock.SimTime);
            sub.text = $"{w.Name.ToUpperInvariant()}   ·   {w.Player.Name}   ·   T+{(int)t.TotalHours:00}:{t.Minutes:00}";

            if (lastSpeed != clock.SpeedIndex)
            {
                lastSpeed = clock.SpeedIndex;
                for (int i = 0; i < speeds.Count; i++) UiKit.Tint(speeds[i], i == lastSpeed ? UiKit.ButtonActive : UiKit.ButtonColor);
            }

            var p = w.Player;
            wcsText.text = "ОГОНЬ: " + p.Wcs.Ru();
            (Color bg, Color fg) = p.Wcs switch
            {
                WeaponControl.Hold => (new Color(0.08f, 0.2f, 0.12f), UiKit.Good),
                WeaponControl.Tight => (new Color(0.24f, 0.18f, 0.05f), UiKit.Warn),
                _ => (new Color(0.3f, 0.07f, 0.06f), UiKit.Bad)
            };
            UiKit.Tint(wcs, bg);
            wcsText.color = fg;

            var sb = new System.Text.StringBuilder();
            foreach (var s in w.Sides)
            {
                if (sb.Length > 0) sb.Append(UiKit.Paint("  :  ", UiKit.Faint));
                sb.Append(UiKit.Paint(s.Score.ToString(), s.Color));
            }
            score.text = sb.ToString();
        }
    }

    /// <summary>Баннеры под верхней панелью: ракетная опасность и пауза.</summary>
    public sealed class Notices
    {
        readonly HudContext ctx;
        readonly Image alertBg;
        readonly Text alertText;
        readonly RectTransform pause;

        public Notices(HudContext ctx, Transform root)
        {
            this.ctx = ctx;
            var a = UiKit.At(root, "Alert", UiKit.TopCenter, new Vector2(0, -64), new Vector2(620, 36));
            alertBg = UiKit.AddImage(a, UiKit.Bad, true);
            alertText = UiKit.AddText(UiKit.Fill(a, "Text", 10, 10), 17, TextAnchor.MiddleCenter, Color.white, FontKind.Bold);

            pause = UiKit.At(root, "Pause", UiKit.TopCenter, new Vector2(0, -64), new Vector2(300, 30));
            UiKit.AddImage(pause, new Color(0.24f, 0.18f, 0.05f, 0.95f), true);
            UiKit.AddText(UiKit.Fill(pause, "Text"), 15, TextAnchor.MiddleCenter, UiKit.Warn, FontKind.Bold, "ПАУЗА   ·   ПРОБЕЛ — ПРОДОЛЖИТЬ");
        }

        public void Update(bool modalOpen)
        {
            int n = 0;
            double nearest = double.MaxValue;
            foreach (var c in ctx.Player.Contacts.Values)
            {
                if (c.Lost || !c.DomainKnown || c.Domain != Domain.Missile) continue;
                n++;
                ctx.NearestOwn(c.Position, out double d);
                if (d < nearest) nearest = d;
            }
            bool alert = n > 0 && !modalOpen;
            alertBg.gameObject.SetActive(alert);
            if (alert)
            {
                float pulse = 0.55f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f);
                alertBg.color = new Color(0.75f, 0.12f, 0.1f, pulse);
                alertText.text = $"РАКЕТНАЯ ОПАСНОСТЬ   ·   РАКЕТ: {n}" + (nearest < double.MaxValue ? $"   ·   БЛИЖАЙШАЯ {Measure.Distance(nearest)}" : "");
            }
            pause.gameObject.SetActive(ctx.World.Clock.Paused && !modalOpen);
            pause.anchoredPosition = new Vector2(0, alert ? -106 : -64);
        }
    }
}
