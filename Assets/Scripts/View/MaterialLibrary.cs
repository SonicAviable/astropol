using System.Collections.Generic;
using UnityEngine;

namespace NavalCommand.View
{
    /// <summary>Неосвещённые материалы с поддержкой цвета вершин (работают и во встроенном конвейере, и в URP).</summary>
    public static class MaterialLibrary
    {
        static Shader unlit;
        static readonly Dictionary<Color, Material> cache = new();

        static Shader Unlit
        {
            get
            {
                if (unlit == null) unlit = Shader.Find("Sprites/Default");
                if (unlit == null) unlit = Shader.Find("Universal Render Pipeline/Unlit");
                return unlit;
            }
        }

        public static Material Get(Color c)
        {
            if (!cache.TryGetValue(c, out var m))
            {
                m = new Material(Unlit) { color = c, name = "Unlit " + c };
                cache[c] = m;
            }
            return m;
        }

        public static Material White => Get(Color.white);
    }
}
