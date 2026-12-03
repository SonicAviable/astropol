using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NavalCommand.UI
{
    /// <summary>Сборка uGUI из кода: панели со скруглением, текст, кнопки, общая палитра.</summary>
    public static class UiKit
    {
        public static readonly Color PanelColor = new(0.035f, 0.07f, 0.11f, 0.92f);
        public static readonly Color BarColor = new(0.02f, 0.045f, 0.075f, 0.96f);
        public static readonly Color PanelBorder = new(0.3f, 0.6f, 0.8f, 0.35f);
        public static readonly Color TextColor = new(0.84f, 0.91f, 0.96f);
        public static readonly Color DimText = new(0.52f, 0.62f, 0.7f);
        public static readonly Color Accent = new(0.38f, 0.82f, 1f);
        public static readonly Color ButtonColor = new(0.09f, 0.16f, 0.23f);
        public static readonly Color ButtonHover = new(0.14f, 0.26f, 0.36f);
        public static readonly Color ButtonActive = new(0.15f, 0.43f, 0.6f);

        public static readonly Vector2 TopLeft = new(0, 1), TopRight = new(1, 1), TopCenter = new(0.5f, 1);
        public static readonly Vector2 BottomLeft = new(0, 0), BottomRight = new(1, 0), BottomCenter = new(0.5f, 0);
        public static readonly Vector2 Center = new(0.5f, 0.5f), MidLeft = new(0, 0.5f), MidRight = new(1, 0.5f);

        static Font font;
        static Sprite rounded;

        public static Font Font => font ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        public static Sprite Rounded => rounded ? rounded : rounded = BuildRounded();

        public static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size,
                                  Color? color = null, bool border = true)
        {
            var img = Rect(parent, name, anchorMin, anchorMax, pivot, pos, size).gameObject.AddComponent<Image>();
            img.sprite = Rounded;
            img.type = Image.Type.Sliced;
            img.color = color ?? PanelColor;
            if (border)
            {
                var o = img.gameObject.AddComponent<Outline>();
                o.effectColor = PanelBorder;
                o.effectDistance = new Vector2(1f, -1f);
            }
            return img;
        }

        public static Text Text(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size,
                                int fontSize, TextAnchor align, Color? color = null)
        {
            var t = Rect(parent, name, anchorMin, anchorMax, pivot, pos, size).gameObject.AddComponent<Text>();
            t.font = Font;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = color ?? TextColor;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Подпись на карте: позиционируется в пикселях экрана, без переноса, с тенью.</summary>
        public static Text Label(Transform parent, string name, int fontSize)
        {
            var t = Text(parent, name, Vector2.zero, Vector2.zero, MidLeft, Vector2.zero, new Vector2(300, 18), fontSize, TextAnchor.MiddleLeft);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.85f);
            s.effectDistance = new Vector2(1f, -1f);
            return t;
        }

        public static Button Button(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size,
                                    string caption, UnityAction onClick, out Text text, int fontSize = 14)
        {
            var img = Panel(parent, name, anchorMin, anchorMax, pivot, pos, size, Color.white, false);
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = ButtonColor;
            cb.selectedColor = ButtonColor;
            cb.highlightedColor = ButtonHover;
            cb.pressedColor = ButtonActive;
            cb.disabledColor = new Color(0.08f, 0.1f, 0.12f);
            cb.fadeDuration = 0.08f;
            b.colors = cb;
            b.onClick.AddListener(onClick);
            text = Text(img.transform, "Caption", Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero, fontSize, TextAnchor.MiddleCenter);
            text.text = caption;
            return b;
        }

        public static void Tint(Button b, Color normal)
        {
            var cb = b.colors;
            if (cb.normalColor == normal) return;
            cb.normalColor = normal;
            cb.selectedColor = normal;
            b.colors = cb;
        }

        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        static Sprite BuildRounded()
        {
            const int s = 32;
            const float r = 6f, half = s / 2f;
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - half) - (half - r), qy = Mathf.Abs(y + 0.5f - half) - (half - r);
                float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
                px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
            }
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "RoundedRect" };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10, 10, 10, 10));
        }
    }
}
