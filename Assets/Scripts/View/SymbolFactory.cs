using System;
using System.Collections.Generic;
using NavalCommand.Sim;
using UnityEngine;

namespace NavalCommand.View
{
    /// <summary>Процедурные тактические знаки по мотивам APP-6: форма рамки — принадлежность и среда, цвет — принадлежность.</summary>
    public static class SymbolFactory
    {
        const int Size = 64;
        static readonly Dictionary<(Relation, Domain), Sprite> cache = new();
        static Sprite bracket, ring, glow;

        public static Color RelationColor(Relation r) => r switch
        {
            Relation.Friendly => new Color(0.45f, 0.78f, 1f),
            Relation.Hostile => new Color(1f, 0.38f, 0.33f),
            Relation.Neutral => new Color(0.5f, 0.95f, 0.5f),
            _ => new Color(1f, 0.88f, 0.35f)
        };

        public static Sprite Get(Relation r, Domain d)
        {
            if (cache.TryGetValue((r, d), out var s)) return s;
            s = d == Domain.Missile
                ? Build(MissileShape(r), RelationColor(r), true)
                : Build(FrameShape(r, d), RelationColor(r), false);
            cache[(r, d)] = s;
            return s;
        }

        public static Sprite Bracket => bracket ? bracket : bracket = BuildBracket();
        public static Sprite Ring => ring ? ring : ring = BuildRadial(r => Mathf.Clamp01(1f - Mathf.Abs(r - 0.86f) / 0.06f));
        public static Sprite Glow => glow ? glow : glow = BuildRadial(r => r >= 1f ? 0f : Mathf.Pow(1f - r, 2.2f));

        static Sprite BuildRadial(Func<float, float> alpha)
        {
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float r = new Vector2((x + 0.5f) / Size * 2f - 1f, (y + 0.5f) / Size * 2f - 1f).magnitude;
                px[y * Size + x] = new Color(1f, 1f, 1f, alpha(r));
            }
            return MakeSprite(px);
        }

        static Func<Vector2, float> FrameShape(Relation r, Domain d)
        {
            switch (r)
            {
                case Relation.Friendly:
                    if (d == Domain.Air) return p => Mathf.Max(Circle(p, new Vector2(0, -0.45f), 0.85f), Above(p, -0.45f));
                    if (d == Domain.Subsurface) return p => Mathf.Max(Circle(p, new Vector2(0, 0.45f), 0.85f), Below(p, 0.45f));
                    if (d == Domain.Land) return p => Box(p, new Vector2(0.85f, 0.58f));
                    return p => Circle(p, Vector2.zero, 0.72f);
                case Relation.Hostile:
                    if (d == Domain.Air) return p => Mathf.Max(Diamond(p, new Vector2(0, -0.4f), 0.95f), Above(p, -0.4f));
                    if (d == Domain.Subsurface) return p => Mathf.Max(Diamond(p, new Vector2(0, 0.4f), 0.95f), Below(p, 0.4f));
                    return p => Diamond(p, Vector2.zero, 0.88f);
                case Relation.Neutral:
                    return p => Box(p, new Vector2(0.68f, 0.68f));
                default:
                    if (d == Domain.Air) return p => Mathf.Max(Clover(p - new Vector2(0, -0.3f)), Above(p, -0.3f));
                    if (d == Domain.Subsurface) return p => Mathf.Max(Clover(p - new Vector2(0, 0.3f)), Below(p, 0.3f));
                    return Clover;
            }
        }

        static Func<Vector2, float> MissileShape(Relation r) =>
            r == Relation.Hostile ? p => Diamond(p, Vector2.zero, 0.62f) : p => Circle(p, Vector2.zero, 0.45f);

        // --- Знаковые функции расстояния (отрицательно внутри) ---
        static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;
        static float Diamond(Vector2 p, Vector2 c, float r) => (Mathf.Abs(p.x - c.x) + Mathf.Abs(p.y - c.y) - r) * 0.7071f;
        static float Above(Vector2 p, float y0) => y0 - p.y;
        static float Below(Vector2 p, float y0) => p.y - y0;

        static float Box(Vector2 p, Vector2 b)
        {
            var d = new Vector2(Mathf.Abs(p.x) - b.x, Mathf.Abs(p.y) - b.y);
            return new Vector2(Mathf.Max(d.x, 0), Mathf.Max(d.y, 0)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0);
        }

        static float Clover(Vector2 p) =>
            Mathf.Min(Mathf.Min(Circle(p, new Vector2(0.36f, 0), 0.42f), Circle(p, new Vector2(-0.36f, 0), 0.42f)),
                      Mathf.Min(Circle(p, new Vector2(0, 0.36f), 0.42f), Circle(p, new Vector2(0, -0.36f), 0.42f)));

        static Sprite Build(Func<Vector2, float> sdf, Color col, bool filled)
        {
            const float aa = 3f / Size, stroke = 0.08f;
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var p = new Vector2((x + 0.5f) / Size * 2f - 1f, (y + 0.5f) / Size * 2f - 1f);
                float d = sdf(p);
                float inside = Mathf.Clamp01(0.5f - d / aa);
                float edge = Mathf.Clamp01(0.5f - (Mathf.Abs(d) - stroke * 0.5f) / aa);
                float a = filled ? inside : Mathf.Max(edge, inside * 0.25f);
                px[y * Size + x] = new Color(col.r, col.g, col.b, a);
            }
            return MakeSprite(px);
        }

        static Sprite BuildBracket()
        {
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = Mathf.Abs((x + 0.5f) / Size * 2f - 1f), v = Mathf.Abs((y + 0.5f) / Size * 2f - 1f);
                bool corner = u > 0.5f && v > 0.5f;
                bool edge = (u > 0.88f && u < 0.98f) || (v > 0.88f && v < 0.98f);
                px[y * Size + x] = corner && edge ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
            return MakeSprite(px);
        }

        static Sprite MakeSprite(Color32[] px)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "TacticalSymbol"
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }
    }
}
