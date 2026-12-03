using System.Collections.Generic;
using UnityEngine;

namespace NavalCommand.View
{
    /// <summary>Короткие эффекты на карте: «пинг» нового контакта, вспышка подрыва. Размер — в пикселях экрана.</summary>
    public sealed class MapEffects : MonoBehaviour
    {
        sealed class Fx
        {
            public SpriteRenderer Renderer;
            public Vector3 Position;
            public Color Color;
            public float Time, Life, StartPx, EndPx;
        }

        Camera cam;
        readonly List<Fx> active = new();
        readonly Stack<Fx> pool = new();

        public void Init(Camera camera) => cam = camera;

        public void Ping(Vector3 world, Color color) => Spawn(world, color, SymbolFactory.Ring, 1.3f, 10f, 54f, 22);

        public void Blast(Vector3 world, bool hit)
        {
            if (hit)
            {
                Spawn(world, new Color(1f, 0.78f, 0.4f, 1f), SymbolFactory.Glow, 1.1f, 14f, 70f, 30);
                Spawn(world, new Color(1f, 0.5f, 0.25f, 0.9f), SymbolFactory.Ring, 1.6f, 12f, 110f, 31);
            }
            else Spawn(world, new Color(0.75f, 0.85f, 0.95f, 0.7f), SymbolFactory.Glow, 0.7f, 6f, 26f, 30);
        }

        void Spawn(Vector3 world, Color color, Sprite sprite, float life, float startPx, float endPx, int order)
        {
            var fx = pool.Count > 0 ? pool.Pop() : new Fx();
            if (fx.Renderer == null)
            {
                var go = new GameObject("Fx");
                go.transform.SetParent(transform, false);
                fx.Renderer = go.AddComponent<SpriteRenderer>();
            }
            fx.Renderer.gameObject.SetActive(true);
            fx.Renderer.sprite = sprite;
            fx.Renderer.sortingOrder = order;
            fx.Position = world;
            fx.Color = color;
            fx.Time = 0f;
            fx.Life = life;
            fx.StartPx = startPx;
            fx.EndPx = endPx;
            active.Add(fx);
        }

        void LateUpdate()
        {
            if (cam == null) return;
            float wpp = 2f * cam.orthographicSize / Mathf.Max(1, Screen.height);
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var fx = active[i];
                fx.Time += Time.unscaledDeltaTime;
                float k = fx.Time / fx.Life;
                if (k >= 1f)
                {
                    fx.Renderer.gameObject.SetActive(false);
                    active.RemoveAt(i);
                    pool.Push(fx);
                    continue;
                }
                float ease = 1f - (1f - k) * (1f - k) * (1f - k);
                float size = Mathf.Lerp(fx.StartPx, fx.EndPx, ease) * wpp;
                var t = fx.Renderer.transform;
                t.position = fx.Position;
                t.localScale = new Vector3(size, size, 1f);
                var c = fx.Color;
                c.a *= Mathf.Pow(1f - k, 1.6f);
                fx.Renderer.color = c;
            }
        }
    }
}
