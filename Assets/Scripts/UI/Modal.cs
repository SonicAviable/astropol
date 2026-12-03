using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NavalCommand.UI
{
    /// <summary>Модальное окно: брифинг с выбором стороны, справка, итог.</summary>
    public sealed class Modal
    {
        readonly GameObject root;
        readonly Text kicker, title, body;
        readonly RectTransform buttons;
        readonly List<GameObject> created = new();
        UnityAction primary;
        bool cancellable;

        public Modal(Transform canvasRoot)
        {
            var dim = UiKit.Fill(canvasRoot, "Modal");
            UiKit.AddImage(dim, new Color(0.005f, 0.01f, 0.02f, 0.72f), false, true);
            root = dim.gameObject;

            var win = UiKit.At(dim, "Window", UiKit.Center, Vector2.zero, new Vector2(940, 640));
            UiKit.Panel(win, true, UiKit.DeepBg);
            kicker = UiKit.AddText(UiKit.Strip(win, "Kicker", 26, 18, 44, 44), 13, TextAnchor.MiddleLeft, UiKit.Accent, FontKind.Bold);
            title = UiKit.AddText(UiKit.Strip(win, "Title", 46, 42, 44, 44), 34, TextAnchor.MiddleLeft, UiKit.TextColor, FontKind.Bold);
            UiKit.AddImage(UiKit.Strip(win, "Rule", 98, 1, 44, 44), UiKit.Line);
            body = UiKit.AddText(UiKit.Fill(win, "Body", 44, 44, 116, 110), 18, TextAnchor.UpperLeft);
            body.lineSpacing = 1.15f;
            buttons = UiKit.Rect(win, "Buttons", UiKit.BottomLeft, UiKit.BottomRight, UiKit.BottomCenter, new Vector2(0, 34), new Vector2(-88, 52));
            root.SetActive(false);
        }

        public bool Open => root.activeSelf;

        public void Show(string kickerText, string titleText, string bodyText, bool canCancel, params (string caption, UnityAction action)[] actions)
        {
            foreach (var go in created) Object.Destroy(go);
            created.Clear();
            kicker.text = kickerText.ToUpperInvariant();
            title.text = titleText;
            body.text = bodyText;
            cancellable = canCancel;

            int n = actions.Length;
            const float w = 300f, gap = 16f;
            float total = n * w + (n - 1) * gap;
            for (int i = 0; i < n; i++)
            {
                var a = actions[i].action;
                var rt = UiKit.At(buttons, "Button" + i, UiKit.MidLeft, Vector2.zero, new Vector2(w, 52));
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(-total / 2f + i * (w + gap), 0);
                var b = UiKit.AddButton(rt, actions[i].caption, () => { Hide(); a?.Invoke(); }, out _, 18);
                if (i == 0) UiKit.Tint(b, UiKit.ButtonActive);
                created.Add(rt.gameObject);
            }
            primary = () => { Hide(); actions[0].action?.Invoke(); };
            root.SetActive(true);
            root.transform.SetAsLastSibling();
        }

        public void Confirm() { if (Open) primary?.Invoke(); }
        public void Cancel() { if (Open && cancellable) Hide(); }
        void Hide() => root.SetActive(false);
    }
}
