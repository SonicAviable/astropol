using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NavalCommand.UI
{
    public enum FontKind { Regular, Bold, Mono, MonoBold }

    /// <summary>Набор для сборки uGUI из кода: палитра, шрифты, раскладка, панели, полосы, кнопки.</summary>
    public static class UiKit
    {
        // ---------- Палитра ----------
        public static readonly Color PanelBg = new(0.02f, 0.045f, 0.07f, 0.9f);
        public static readonly Color DeepBg = new(0.012f, 0.028f, 0.045f, 0.97f);
        public static readonly Color Line = new(0.25f, 0.5f, 0.66f, 0.3f);
        public static readonly Color Accent = new(0.36f, 0.82f, 1f);
        public static readonly Color AccentSoft = new(0.36f, 0.82f, 1f, 0.14f);
        public static readonly Color TextColor = new(0.86f, 0.92f, 0.96f);
        public static readonly Color Dim = new(0.52f, 0.62f, 0.7f);
        public static readonly Color Faint = new(0.32f, 0.41f, 0.49f);
        public static readonly Color Good = new(0.46f, 0.88f, 0.55f);
        public static readonly Color Warn = new(0.98f, 0.78f, 0.33f);
        public static readonly Color Bad = new(1f, 0.4f, 0.35f);
        public static readonly Color ButtonColor = new(0.07f, 0.13f, 0.19f);
        public static readonly Color ButtonHover = new(0.12f, 0.23f, 0.32f);
        public static readonly Color ButtonActive = new(0.13f, 0.4f, 0.56f);
        public static readonly Color RowHover = new(0.36f, 0.82f, 1f, 0.08f);

        // ---------- Якоря ----------
        public static readonly Vector2 TopLeft = new(0, 1), TopRight = new(1, 1), TopCenter = new(0.5f, 1);
        public static readonly Vector2 BottomLeft = new(0, 0), BottomRight = new(1, 0), BottomCenter = new(0.5f, 0);
        public static readonly Vector2 Center = new(0.5f, 0.5f), MidLeft = new(0, 0.5f), MidRight = new(1, 0.5f);

        static readonly Font[] fonts = new Font[4];
        static Sprite rounded;

        public static Font GetFont(FontKind kind)
        {
            int i = (int)kind;
            if (fonts[i]) return fonts[i];
            string file = kind switch
            {
                FontKind.Bold => "Fonts/PTSansNarrow-Bold",
                FontKind.Mono => "Fonts/IBMPlexMono-Regular",
                FontKind.MonoBold => "Fonts/IBMPlexMono-SemiBold",
                _ => "Fonts/PTSansNarrow-Regular"
            };
            fonts[i] = Resources.Load<Font>(file);
            if (!fonts[i]) fonts[i] = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return fonts[i];
        }

        public static Sprite Rounded => rounded ? rounded : rounded = BuildRounded();

        // ---------- Раскладка ----------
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

        /// <summary>Элемент, привязанный к точке родителя (якорь = опорная точка).</summary>
        public static RectTransform At(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size) =>
            Rect(parent, name, anchor, anchor, anchor, pos, size);

        /// <summary>Растянуть по родителю с отступами.</summary>
        public static RectTransform Fill(Transform parent, string name, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Полоса во всю ширину родителя на расстоянии top от верха.</summary>
        public static RectTransform Strip(Transform parent, string name, float top, float height, float left = 0, float right = 0)
        {
            var rt = Rect(parent, name, TopLeft, TopRight, TopCenter, Vector2.zero, Vector2.zero);
            rt.offsetMin = new Vector2(left, -top - height);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        // ---------- Компоненты ----------
        public static Text AddText(RectTransform rt, int size, TextAnchor align, Color? color = null, FontKind kind = FontKind.Regular, string text = null)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = GetFont(kind);
            t.fontSize = size;
            t.alignment = align;
            t.color = color ?? TextColor;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            if (text != null) t.text = text;
            return t;
        }

        public static Text Text(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align,
                                Color? color = null, FontKind kind = FontKind.Regular, string text = null) =>
            AddText(At(parent, name, anchor, pos, size), fontSize, align, color, kind, text);

        /// <summary>Подпись на карте: позиционируется в пикселях экрана, без переноса, с тенью.</summary>
        public static Text Label(Transform parent, string name, int fontSize)
        {
            var t = AddText(At(parent, name, Vector2.zero, Vector2.zero, new Vector2(320, 18)), fontSize, TextAnchor.MiddleLeft, null, FontKind.Bold);
            t.rectTransform.pivot = MidLeft;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.9f);
            s.effectDistance = new Vector2(1f, -1f);
            return t;
        }

        public static Image AddImage(RectTransform rt, Color color, bool rounded = false, bool raycast = false)
        {
            var img = rt.gameObject.AddComponent<Image>();
            if (rounded) { img.sprite = Rounded; img.type = Image.Type.Sliced; }
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>Фон панели: тёмное стекло, тонкая рамка и акцентная линия сверху. Перехватывает клики.</summary>
        public static Image Panel(RectTransform rt, bool accent = true, Color? color = null)
        {
            var img = AddImage(rt, color ?? PanelBg, true, true);
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = Line;
            o.effectDistance = new Vector2(1f, -1f);
            if (accent) AddImage(Strip(rt, "Accent", 0, 2, 6, 6), new Color(Accent.r, Accent.g, Accent.b, 0.7f));
            return img;
        }

        public static Button AddButton(RectTransform rt, string caption, UnityAction onClick, out Text label, int size = 14, FontKind kind = FontKind.Bold)
        {
            var img = AddImage(rt, Color.white, true, true);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = ButtonColor;
            cb.selectedColor = ButtonColor;
            cb.highlightedColor = ButtonHover;
            cb.pressedColor = ButtonActive;
            cb.disabledColor = new Color(0.06f, 0.08f, 0.1f);
            cb.fadeDuration = 0.08f;
            b.colors = cb;
            if (onClick != null) b.onClick.AddListener(onClick);
            label = AddText(Fill(rt, "Caption", 4, 4), size, TextAnchor.MiddleCenter, TextColor, kind, caption);
            return b;
        }

        /// <summary>Прозрачная кнопка-строка с подсветкой при наведении (для списков).</summary>
        public static Button AddRowButton(RectTransform rt, UnityAction onClick)
        {
            var img = AddImage(rt, Color.white, true, true);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = new Color(1, 1, 1, 0);
            cb.selectedColor = new Color(1, 1, 1, 0);
            cb.highlightedColor = RowHover;
            cb.pressedColor = AccentSoft;
            cb.fadeDuration = 0.06f;
            b.colors = cb;
            b.onClick.AddListener(onClick);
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

        public static Image Icon(Transform parent, string name, Vector2 anchor, Vector2 pos, float size, Sprite sprite)
        {
            var img = AddImage(At(parent, name, anchor, pos, new Vector2(size, size)), Color.white);
            img.sprite = sprite;
            img.preserveAspect = true;
            return img;
        }

        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
        public static string Paint(string s, Color c) => $"<color={Hex(c)}>{s}</color>";

        static Sprite BuildRounded()
        {
            const int s = 32;
            const float r = 5f, half = s / 2f;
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
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(8, 8, 8, 8));
        }
    }

    /// <summary>Горизонтальная полоса заполнения (боеспособность, боезапас).</summary>
    public sealed class ProgressBar
    {
        readonly RectTransform fill;
        readonly Image fillImage;

        public ProgressBar(RectTransform rt)
        {
            UiKit.AddImage(rt, new Color(1f, 1f, 1f, 0.07f));
            fill = UiKit.Fill(rt, "Fill");
            fillImage = UiKit.AddImage(fill, UiKit.Good);
        }

        public void Set(float value, Color color)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
            fill.offsetMax = Vector2.zero;
            fillImage.color = color;
        }

        public static Color HealthColor(float f) => f > 0.6f ? UiKit.Good : f > 0.3f ? UiKit.Warn : UiKit.Bad;
    }
}
