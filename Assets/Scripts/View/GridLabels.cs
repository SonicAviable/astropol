using System.Collections.Generic;
using NavalCommand.Core;
using NavalCommand.UI;
using UnityEngine;
using UnityEngine.UI;

namespace NavalCommand.View
{
    /// <summary>Подписи широт и долгот у краёв экрана; шаг подбирается по масштабу.</summary>
    public sealed class GridLabels
    {
        static readonly float[] Steps = { 0.25f, 0.5f, 1f, 2f, 5f, 10f, 15f, 30f };
        readonly RectTransform root;
        readonly List<Text> pool = new();
        int used;

        public GridLabels(RectTransform root) { this.root = root; }

        public void Draw(Camera cam)
        {
            used = 0;
            float wpp = 2f * cam.orthographicSize / Mathf.Max(1, Screen.height);
            float step = Steps[Steps.Length - 1];
            foreach (var s in Steps) if (s / wpp >= 150f) { step = s; break; }

            float hud = Mathf.Sqrt(Screen.width / 1920f * (Screen.height / 1080f));
            var bl = cam.ScreenToWorldPoint(Vector3.zero);
            var tr = cam.ScreenToWorldPoint(new Vector3(Screen.width, Screen.height, 0f));

            float topY = Screen.height - 66f * hud;
            for (float lon = Mathf.Ceil(bl.x / step) * step; lon <= tr.x; lon += step)
            {
                if (lon < -180f || lon > 180f) continue;
                float sx = cam.WorldToScreenPoint(new Vector3(lon, 0f, 0f)).x;
                Put($"{Mathf.Abs(lon):0.##}°{(lon >= 0 ? "В" : "З")}", new Vector2(sx + 4f, topY));
            }

            float leftX = (12f + 320f + 14f) * hud;
            var geoBottom = MapProjection.ToGeo(bl);
            var geoTop = MapProjection.ToGeo(tr);
            for (float lat = Mathf.Ceil((float)geoBottom.Lat / step) * step; lat <= geoTop.Lat; lat += step)
            {
                if (Mathf.Abs(lat) > 85f) continue;
                float sy = cam.WorldToScreenPoint(new Vector3(0f, (float)MapProjection.MercY(lat), 0f)).y;
                Put($"{Mathf.Abs(lat):0.##}°{(lat >= 0 ? "С" : "Ю")}", new Vector2(leftX, sy + 8f));
            }

            for (int i = used; i < pool.Count; i++) pool[i].enabled = false;
        }

        void Put(string text, Vector2 screen)
        {
            if (used == pool.Count)
            {
                var t = UiKit.AddText(UiKit.At(root, "Grid", Vector2.zero, Vector2.zero, new Vector2(90, 16)), 11, TextAnchor.MiddleLeft,
                                      new Color(0.42f, 0.55f, 0.66f, 0.85f), FontKind.Mono);
                t.rectTransform.pivot = UiKit.MidLeft;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                pool.Add(t);
            }
            var label = pool[used++];
            label.enabled = true;
            if (label.text != text) label.text = text;
            label.rectTransform.position = screen;
        }
    }
}
