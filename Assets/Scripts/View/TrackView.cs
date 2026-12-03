using NavalCommand.Core;
using NavalCommand.Sim;
using NavalCommand.UI;
using UnityEngine;
using UnityEngine.UI;

namespace NavalCommand.View
{
    /// <summary>Отметка на карте: знак постоянного экранного размера, вектор движения, эллипс ошибки, подпись.</summary>
    public sealed class TrackView
    {
        const int RingSegments = 48;

        readonly GameObject root;
        readonly SpriteRenderer symbol, bracket;
        readonly LineRenderer vector, ring, trail;
        readonly System.Collections.Generic.List<Vector3> history = new();
        readonly Text label;
        Relation relation;
        Domain domain;
        bool hasSprite;
        string labelText;

        public Unit Unit;
        public Contact Contact;
        public bool Used, OnScreen;
        public Vector2 ScreenPos;
        public Domain Domain => domain;

        public TrackView(Transform parent, RectTransform labelRoot)
        {
            root = new GameObject("Track");
            root.transform.SetParent(parent, false);
            symbol = NewSprite("Symbol", 20);
            bracket = NewSprite("Bracket", 21);
            bracket.sprite = SymbolFactory.Bracket;
            bracket.color = new Color(1f, 1f, 1f, 0.9f);
            vector = Lines.Create(root.transform, "Vector", 15);
            ring = Lines.Create(root.transform, "Uncertainty", 10);
            ring.loop = true;
            trail = Lines.Create(root.transform, "Trail", 14);
            trail.enabled = false;
            label = UiKit.Label(labelRoot, "Label", 12);
        }

        SpriteRenderer NewSprite(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            return sr;
        }

        public void Place(Camera cam, float wpp, GeoPoint pos, Relation rel, Domain dom, double headingDeg, double speedMps,
                          double errorM, string text, bool selected, float alpha, bool showLabel)
        {
            Used = true;
            if (!hasSprite || rel != relation || dom != domain)
            {
                symbol.sprite = SymbolFactory.Get(rel, dom);
                relation = rel;
                domain = dom;
                hasSprite = true;
            }

            Vector3 w = MapProjection.ToWorld(pos);
            root.transform.position = w;
            bool missile = dom == Domain.Missile;
            float size = (missile ? 10f : 26f) * wpp;
            symbol.transform.localScale = new Vector3(size, size, 1f);
            symbol.color = new Color(1f, 1f, 1f, alpha);
            bracket.enabled = selected;
            if (selected) bracket.transform.localScale = new Vector3(size * 1.45f, size * 1.45f, 1f);

            Color c = SymbolFactory.RelationColor(rel);
            c.a = 0.9f * alpha;

            if (speedMps > 0.5)
            {
                float rad = (float)headingDeg * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f);
                float px = missile ? 14f : 12f + 26f * Mathf.Sqrt(Mathf.Clamp01((float)(Measure.ToKts(speedMps) / 900.0)));
                vector.enabled = true;
                vector.positionCount = 2;
                vector.SetPosition(0, w + dir * (size * 0.45f));
                vector.SetPosition(1, w + dir * (size * 0.45f + px * wpp));
                vector.widthMultiplier = 1.6f * wpp;
                Lines.SetColor(vector, c);
            }
            else vector.enabled = false;

            float r = errorM > 0 ? (float)(errorM / MapProjection.MetersPerUnit(pos.Lat)) : 0f;
            if (r / wpp > 9f)
            {
                ring.enabled = true;
                ring.positionCount = RingSegments;
                for (int i = 0; i < RingSegments; i++)
                {
                    float a = i * Mathf.PI * 2f / RingSegments;
                    ring.SetPosition(i, w + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r);
                }
                ring.widthMultiplier = 1.2f * wpp;
                var rc = c;
                rc.a = 0.4f * alpha;
                Lines.SetColor(ring, rc);
            }
            else ring.enabled = false;

            if (missile) DrawTrail(w, wpp, c);

            Vector3 sp = cam.WorldToScreenPoint(w);
            ScreenPos = sp;
            OnScreen = sp.x > -40 && sp.y > -40 && sp.x < Screen.width + 40 && sp.y < Screen.height + 40;
            bool lbl = showLabel && OnScreen && !missile;
            label.enabled = lbl;
            if (!lbl) return;
            if (labelText != text) { labelText = text; label.text = text; }
            label.rectTransform.position = new Vector3(sp.x + 18f, sp.y, 0f);
            label.color = Color.Lerp(new Color(c.r, c.g, c.b, alpha), new Color(1f, 1f, 1f, alpha), 0.35f);
        }

        /// <summary>Затухающий след ракеты.</summary>
        void DrawTrail(Vector3 w, float wpp, Color c)
        {
            if (history.Count == 0 || (history[history.Count - 1] - w).sqrMagnitude > 1e-6f)
            {
                history.Add(w);
                if (history.Count > 48) history.RemoveAt(0);
            }
            trail.enabled = history.Count > 1;
            if (!trail.enabled) return;
            trail.positionCount = history.Count;
            for (int i = 0; i < history.Count; i++) trail.SetPosition(i, history[i]);
            trail.widthMultiplier = 1.4f * wpp;
            trail.startColor = new Color(c.r, c.g, c.b, 0f);
            trail.endColor = new Color(c.r, c.g, c.b, 0.75f);
        }

        public void Destroy()
        {
            Object.Destroy(root);
            Object.Destroy(label.gameObject);
        }
    }
}
