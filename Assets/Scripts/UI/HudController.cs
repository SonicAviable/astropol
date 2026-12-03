using NavalCommand.Input;
using NavalCommand.Sim;
using NavalCommand.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NavalCommand.UI
{
    /// <summary>Интерфейс командного пункта: собирает панели и обновляет их каждый кадр.</summary>
    public sealed class HudController : MonoBehaviour
    {
        const string HelpText =
            "<b>Мышь</b>\n" +
            "ЛКМ — выбрать единицу или контакт;  ЛКМ-рамка — выбрать группу;  Shift — добавить к выбору\n" +
            "ПКМ по карте — курс;  Shift+ПКМ — добавить точку маршрута;  ПКМ по цели — атака\n" +
            "ПКМ- или СКМ-протяжка — сдвиг карты;  колесо — масштаб к курсору\n" +
            "Двойной щелчок по строке боевого состава — к единице;  Ctrl+щелчок по контакту в списке — атака\n\n" +
            "<b>Клавиатура</b>\n" +
            "Пробел — пауза;  1–7 — темп ×1…×900;  + / − — быстрее / медленнее\n" +
            "F — режим огня (запрещён → ограничен → свободный)\n" +
            "R — РЛС: излучение / радиомолчание;  Del — сбросить маршрут\n" +
            "Tab — следующая единица;  H — к выбранному;  L — подписи;  Esc — снять выбор\n" +
            "Ctrl+G — режим наблюдателя (видна вся обстановка, для отладки)\n\n" +
            "<b>Обстановка</b>\n" +
            "Синие знаки — свои, красные — противник, жёлтые — не опознаны. Круг вокруг контакта — ошибка места. " +
            "Контакты по пеленгу СРТР неточны: для пуска нужна РЛС-проводка (своя или переданная по линии связи).";

        HudContext ctx;
        Canvas canvas;
        TopBar top;
        Notices notices;
        ForcesPanel forces;
        ObjectCard card;
        LogPanel log;
        StatusBar status;
        Tooltip tooltip;
        Modal modal;
        bool resultShown;

        public bool ModalOpen => modal != null && modal.Open;

        public void Init(SimWorld world, Camera cam, SelectionState selection, MapOverlay overlay, MapCameraController camCtl)
        {
            ctx = new HudContext { World = world, Camera = cam, Selection = selection, Overlay = overlay, CameraController = camCtl };
            if (EventSystem.current == null) new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var go = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            canvas.pixelPerfect = false;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)go.transform;

            top = new TopBar(ctx, root);
            notices = new Notices(ctx, root);
            forces = new ForcesPanel(ctx, root);
            card = new ObjectCard(ctx, root);
            log = new LogPanel(ctx, root);
            status = new StatusBar(ctx, root, canvas);
            tooltip = new Tooltip(ctx, root);
            modal = new Modal(root);

            ShowBriefing();
        }

        void ShowBriefing()
        {
            var w = ctx.World;
            modal.Show("Брифинг", w.Name, w.Briefing, false,
                ("ИГРАТЬ ЗА " + w.Sides[0].Name.ToUpperInvariant(), () => Choose(w.Sides[0])),
                ("ИГРАТЬ ЗА " + w.Sides[1].Name.ToUpperInvariant(), () => Choose(w.Sides[1])));
        }

        void Choose(Side side)
        {
            var w = ctx.World;
            w.SetPlayer(side);
            ctx.Selection.Clear();
            foreach (var u in w.Units)
                if (u.Side == side && u.Domain == Domain.Surface) { ctx.Focus(u.Position); break; }
            w.Clock.SetSpeed(1);
            w.Notify(side, Severity.Info, $"Вы командуете силами: {side.Name}. Режим огня — ОГРАНИЧЕН.");
        }

        public void CloseModal() => modal.Confirm();
        public void CancelModal() => modal.Cancel();

        public void ToggleHelp()
        {
            if (ModalOpen) { modal.Cancel(); return; }
            modal.Show("Справка", "Управление", HelpText, true, ("ЗАКРЫТЬ", null));
        }

        void Update()
        {
            if (ctx == null) return;
            float dt = Time.unscaledDeltaTime;
            ctx.Selection.Prune();
            top.Update();
            notices.Update(ModalOpen);
            forces.Update(dt);
            card.Update(dt);
            log.Update();
            status.Update();
            tooltip.Update(ModalOpen);

            var w = ctx.World;
            if (w.Result != null && !resultShown)
            {
                resultShown = true;
                modal.Show("Итог сценария", w.Result.StartsWith("ПОБЕДА") ? "Победа" : "Поражение",
                           w.Result + "\n\nСчёт: " + string.Join("  :  ", System.Linq.Enumerable.Select(w.Sides, s => $"{s.Name} {s.Score}")) +
                           "\n\nМожно продолжить наблюдение за обстановкой.", true, ("ПРОДОЛЖИТЬ", null));
            }
        }
    }
}
