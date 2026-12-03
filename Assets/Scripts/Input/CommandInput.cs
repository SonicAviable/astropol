using System.Collections.Generic;
using NavalCommand.Core;
using NavalCommand.Sim;
using NavalCommand.UI;
using NavalCommand.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NavalCommand.Input
{
    /// <summary>Мышь и клавиатура: выделение, рамка, приказы, панорама, горячие клавиши.</summary>
    public sealed class CommandInput : MonoBehaviour
    {
        const float DragThresholdSq = 36f;
        static readonly Key[] SpeedKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7 };

        SimWorld world;
        Camera cam;
        SelectionState selection;
        MapOverlay overlay;
        HudController hud;
        MapCameraController camCtl;
        RectTransform box;
        readonly List<Unit> buffer = new();

        Vector2 lastMouse, lmbDown, rmbDown;
        bool lmbActive, lmbDrag, rmbActive, rmbDrag;
        int tabIndex;

        public void Init(SimWorld w, Camera c, SelectionState s, MapOverlay o, HudController h, MapCameraController cc)
        {
            world = w;
            cam = c;
            selection = s;
            overlay = o;
            hud = h;
            camCtl = cc;

            var img = UiKit.Rect(overlay.LabelRoot, "SelectionBox", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            img.color = new Color(0.4f, 0.8f, 1f, 0.1f);
            img.raycastTarget = false;
            var o2 = img.gameObject.AddComponent<Outline>();
            o2.effectColor = new Color(0.4f, 0.8f, 1f, 0.8f);
            box = img.rectTransform;
            box.gameObject.SetActive(false);
        }

        void Update()
        {
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            camCtl.Tick(Time.unscaledDeltaTime);
            if (mouse == null) return;

            Vector2 mp = mouse.position.ReadValue();
            Vector2 delta = mp - lastMouse;
            lastMouse = mp;

            if (kb != null && kb.f1Key.wasPressedThisFrame) hud.ToggleHelp();
            if (hud.ModalOpen)
            {
                if (kb != null && kb.enterKey.wasPressedThisFrame) hud.CloseModal();
                if (kb != null && kb.escapeKey.wasPressedThisFrame) hud.CancelModal();
                lmbActive = rmbActive = false;
                return;
            }

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool shift = kb != null && kb.shiftKey.isPressed;

            float scroll = mouse.scroll.ReadValue().y;
            if (!overUi && Mathf.Abs(scroll) > 0.01f) camCtl.ZoomAt(mp, Mathf.Sign(scroll));
            if (mouse.middleButton.isPressed) camCtl.Pan(delta);

            // ЛКМ: выбор / рамка
            if (mouse.leftButton.wasPressedThisFrame && !overUi) { lmbActive = true; lmbDrag = false; lmbDown = mp; }
            if (lmbActive && mouse.leftButton.isPressed)
            {
                if (!lmbDrag && (mp - lmbDown).sqrMagnitude > DragThresholdSq) lmbDrag = true;
                if (lmbDrag) ShowBox(lmbDown, mp);
            }
            if (lmbActive && mouse.leftButton.wasReleasedThisFrame)
            {
                lmbActive = false;
                box.gameObject.SetActive(false);
                if (lmbDrag) BoxSelect(lmbDown, mp, shift);
                else ClickSelect(mp, shift);
            }

            // ПКМ: щелчок — приказ, протяжка — панорама
            if (mouse.rightButton.wasPressedThisFrame && !overUi) { rmbActive = true; rmbDrag = false; rmbDown = mp; }
            if (rmbActive && mouse.rightButton.isPressed)
            {
                if (!rmbDrag && (mp - rmbDown).sqrMagnitude > DragThresholdSq) rmbDrag = true;
                if (rmbDrag) camCtl.Pan(delta);
            }
            if (rmbActive && mouse.rightButton.wasReleasedThisFrame)
            {
                rmbActive = false;
                if (!rmbDrag) Order(mp, shift);
            }

            if (kb != null) Keys(kb);
        }

        void ClickSelect(Vector2 mp, bool additive)
        {
            var v = overlay.Pick(mp);
            if (v == null) { if (!additive) selection.Clear(); return; }
            if (v.Unit != null && v.Unit.Side == world.Player && !(v.Unit is Missile)) selection.Select(v.Unit, additive);
            else if (v.Contact != null) selection.SelectContact(v.Contact);
        }

        void BoxSelect(Vector2 a, Vector2 b, bool additive)
        {
            var r = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            buffer.Clear();
            foreach (var v in overlay.Views)
                if (v.Unit != null && v.Unit.Side == world.Player && !(v.Unit is Missile) && r.Contains(v.ScreenPos)) buffer.Add(v.Unit);
            if (buffer.Count > 0 || !additive) selection.SetUnits(buffer, additive);
        }

        void Order(Vector2 mp, bool append)
        {
            if (selection.Units.Count == 0) return;
            var v = overlay.Pick(mp);
            if (v?.Contact != null && v.Contact.ShownRelation != Relation.Friendly)
            {
                PlayerCommands.Attack(world, selection.Units, v.Contact);
                return;
            }
            var wp = cam.ScreenToWorldPoint(new Vector3(mp.x, mp.y, 0f));
            PlayerCommands.MoveTo(world, selection.Units, MapProjection.ToGeo(wp), append);
        }

        void ShowBox(Vector2 a, Vector2 b)
        {
            box.gameObject.SetActive(true);
            box.position = new Vector3(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), 0f);
            box.sizeDelta = new Vector2(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
        }

        void Keys(Keyboard kb)
        {
            var clock = world.Clock;
            if (kb.spaceKey.wasPressedThisFrame) clock.TogglePause();
            for (int i = 0; i < SpeedKeys.Length; i++)
                if (kb[SpeedKeys[i]].wasPressedThisFrame) clock.SetSpeed(i + 1);
            if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) clock.Faster();
            if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) clock.Slower();

            if (kb.fKey.wasPressedThisFrame) PlayerCommands.CycleWcs(world);
            if (kb.rKey.wasPressedThisFrame) PlayerCommands.ToggleRadar(world, selection.Units);
            if (kb.deleteKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame) PlayerCommands.ClearRoute(selection.Units);
            if (kb.lKey.wasPressedThisFrame) overlay.ShowLabels = !overlay.ShowLabels;
            if (kb.gKey.wasPressedThisFrame && kb.ctrlKey.isPressed) overlay.ObserverMode = !overlay.ObserverMode;
            if (kb.escapeKey.wasPressedThisFrame) selection.Clear();
            if (kb.hKey.wasPressedThisFrame || kb.homeKey.wasPressedThisFrame) CenterOnSelection();
            if (kb.tabKey.wasPressedThisFrame) CycleUnits();

            var pan = Vector2.zero;
            if (kb.leftArrowKey.isPressed) pan.x += 1;
            if (kb.rightArrowKey.isPressed) pan.x -= 1;
            if (kb.upArrowKey.isPressed) pan.y -= 1;
            if (kb.downArrowKey.isPressed) pan.y += 1;
            if (pan != Vector2.zero) camCtl.Pan(pan * (700f * Time.unscaledDeltaTime));
        }

        void CenterOnSelection()
        {
            if (selection.Units.Count > 0) camCtl.CenterOn(MapProjection.ToWorld(selection.Units[0].Position));
            else if (selection.Contact != null) camCtl.CenterOn(MapProjection.ToWorld(selection.Contact.Position));
        }

        void CycleUnits()
        {
            buffer.Clear();
            foreach (var u in world.Units)
                if (u.IsAlive && u.Side == world.Player && !(u is Missile)) buffer.Add(u);
            if (buffer.Count == 0) return;
            tabIndex = (tabIndex + 1) % buffer.Count;
            selection.Select(buffer[tabIndex], false);
            CenterOnSelection();
        }
    }
}
