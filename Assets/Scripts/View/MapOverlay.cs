using System.Collections.Generic;
using NavalCommand.Core;
using NavalCommand.Sim;
using UnityEngine;

namespace NavalCommand.View
{
    /// <summary>
    /// Тактическая обстановка глазами игрока: свои силы — истинные, чужие — только контакты.
    /// Плюс маршруты и зоны датчиков/оружия выделенных единиц.
    /// </summary>
    public sealed class MapOverlay : MonoBehaviour
    {
        SimWorld world;
        Camera cam;
        SelectionState selection;
        MapEffects effects;
        GridLabels grid;
        Transform tracks, overlays;
        readonly Dictionary<object, TrackView> views = new();
        readonly List<object> unused = new();
        readonly List<LineRenderer> pool = new();
        int poolUsed;

        public bool ObserverMode;
        public bool ShowLabels = true;
        public RectTransform LabelRoot { get; private set; }
        public IEnumerable<TrackView> Views => views.Values;

        public void Init(SimWorld w, Camera c, SelectionState s, MapEffects fx)
        {
            world = w;
            cam = c;
            selection = s;
            effects = fx;
            world.Detonation += OnDetonation;
            tracks = new GameObject("Tracks").transform;
            tracks.SetParent(transform, false);
            overlays = new GameObject("Overlays").transform;
            overlays.SetParent(transform, false);

            var canvasGo = new GameObject("LabelCanvas", typeof(Canvas));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;
            LabelRoot = (RectTransform)canvasGo.transform;
            grid = new GridLabels(LabelRoot);
        }

        void OnDestroy()
        {
            if (world != null) world.Detonation -= OnDetonation;
        }

        /// <summary>Подрыв показываем, только если игрок мог его наблюдать.</summary>
        void OnDetonation(GeoPoint at, bool hit, Unit weapon, Unit target)
        {
            var p = world.Player;
            if (ObserverMode || weapon.Side == p || target.Side == p || p.Contacts.ContainsKey(target))
                effects.Blast(MapProjection.ToWorld(at), hit);
        }

        /// <summary>Ближайшая к точке экрана отметка в радиусе radiusPx.</summary>
        public TrackView Pick(Vector2 screen, float radiusPx = 16f)
        {
            TrackView best = null;
            float bestD = radiusPx * radiusPx;
            foreach (var v in views.Values)
            {
                if (!v.OnScreen) continue;
                float d = (v.ScreenPos - screen).sqrMagnitude;
                if (v.Domain == Domain.Missile) d *= 2f; // корабли и самолёты важнее ракет
                if (d < bestD) { bestD = d; best = v; }
            }
            return best;
        }

        void LateUpdate()
        {
            if (world == null) return;
            float wpp = 2f * cam.orthographicSize / Mathf.Max(1, Screen.height);
            var player = world.Player;
            foreach (var v in views.Values) v.Used = false;

            foreach (var u in world.Units)
            {
                if (!u.IsAlive || !u.Class.Detectable) continue;
                bool own = u.Side == player;
                if (!own && !ObserverMode) continue;
                var v = View(u, out _);
                v.Unit = u;
                v.Contact = null;
                v.Place(cam, wpp, u.Position, player.RelationTo(u.Side), u.Domain, u.HeadingDeg, u.SpeedMps, 0,
                        u.Name, selection.Contains(u), 1f, ShowLabels);
            }

            if (!ObserverMode)
                foreach (var c in player.Contacts.Values)
                {
                    if (!c.Target.Class.Detectable) continue;
                    var v = View(c, out bool created);
                    if (created && c.Domain != Domain.Missile)
                        effects.Ping(MapProjection.ToWorld(c.Position), SymbolFactory.RelationColor(c.ShownRelation));
                    v.Unit = null;
                    v.Contact = c;
                    v.Place(cam, wpp, c.Position, c.ShownRelation, c.DomainKnown ? c.Domain : Domain.Surface, c.CourseDeg,
                            c.RadarTrack ? c.SpeedMps : 0, c.ErrorM, c.DisplayName, selection.Contact == c, c.Lost ? 0.4f : 1f, ShowLabels);
                }

            unused.Clear();
            foreach (var kv in views) if (!kv.Value.Used) unused.Add(kv.Key);
            foreach (var k in unused) { views[k].Destroy(); views.Remove(k); }

            DrawSelection(wpp);
            grid.Draw(cam);
        }

        TrackView View(object key, out bool created)
        {
            created = !views.TryGetValue(key, out var v);
            if (created) views[key] = v = new TrackView(tracks, LabelRoot);
            return v;
        }

        void DrawSelection(float wpp)
        {
            poolUsed = 0;
            foreach (var u in selection.Units)
            {
                if (!u.IsAlive) continue;
                if (u.Waypoints.Count > 0)
                {
                    var lr = Line(new Color(0.4f, 0.85f, 1f, 0.8f), wpp * 1.4f);
                    lr.loop = false;
                    int n = u.Waypoints.Count + 1 + (u.LoopWaypoints ? 1 : 0);
                    lr.positionCount = n;
                    lr.SetPosition(0, MapProjection.ToWorld(u.Position));
                    for (int i = 0; i < u.Waypoints.Count; i++) lr.SetPosition(i + 1, MapProjection.ToWorld(u.Waypoints[i]));
                    if (u.LoopWaypoints) lr.SetPosition(n - 1, MapProjection.ToWorld(u.Waypoints[0]));
                }
                if (u.InterceptContact != null)
                {
                    var lr = Line(new Color(1f, 0.6f, 0.25f, 0.85f), wpp * 1.4f);
                    lr.loop = false;
                    lr.positionCount = 2;
                    lr.SetPosition(0, MapProjection.ToWorld(u.Position));
                    lr.SetPosition(1, MapProjection.ToWorld(u.InterceptContact.Position));
                }
            }

            if (selection.Units.Count == 1 && selection.Units[0].IsAlive)
            {
                var u = selection.Units[0];
                foreach (var s in u.Sensors)
                    if (s.Def.Kind == SensorKind.Radar)
                        Lines.GeoCircle(Line(new Color(0.4f, 0.8f, 1f, u.RadarActive ? 0.35f : 0.12f), wpp), u.Position, s.Def.RangeM);
                foreach (var mt in u.Mounts)
                    if (mt.Rounds > 0 && !mt.Weapon.IsGun)
                        Lines.GeoCircle(Line(WeaponColor(mt.Weapon), wpp * 1.2f), u.Position, mt.Weapon.RangeM);
            }

            for (int i = poolUsed; i < pool.Count; i++) pool[i].enabled = false;
        }

        static Color WeaponColor(WeaponDef w) =>
            (w.Targets & TargetMask.Surface) != 0 ? new Color(1f, 0.55f, 0.3f, 0.55f) : new Color(1f, 0.85f, 0.35f, 0.45f);

        LineRenderer Line(Color c, float width)
        {
            if (poolUsed == pool.Count) pool.Add(Lines.Create(overlays, "Overlay", 12));
            var lr = pool[poolUsed++];
            lr.enabled = true;
            Lines.SetColor(lr, c);
            lr.widthMultiplier = width;
            return lr;
        }
    }
}
