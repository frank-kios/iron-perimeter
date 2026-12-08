using System.Collections.Generic;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>
    /// Shared, cached flat-colour materials (one per colour) so the SRP Batcher can batch everything.
    /// Shaders are injected from serialized references because Shader.Find is stripped from player builds.
    /// </summary>
    public sealed class MaterialLibrary
    {
        private readonly Shader _lit;
        private readonly Shader _unlit;
        private readonly Dictionary<int, Material> _litCache = new Dictionary<int, Material>();
        private readonly Dictionary<int, Material> _unlitCache = new Dictionary<int, Material>();
        private readonly Dictionary<int, Material> _flatCache = new Dictionary<int, Material>();

        public MaterialLibrary(Shader lit, Shader unlit)
        {
            _lit = lit;
            _unlit = unlit;
        }

        public Material Lit(Color color) => Get(_litCache, _lit, color, true);

        public Material Unlit(Color color) => Get(_unlitCache, _unlit, color, false);

        /// <summary>Unlit and double-sided, for the flat 2D board meshes (never culled, whatever the triangle winding).</summary>
        public Material Flat(Color color)
        {
            var material = Get(_flatCache, _unlit, color, false);
            material.SetFloat("_Cull", 0f);
            return material;
        }

        private static Material Get(Dictionary<int, Material> cache, Shader shader, Color color, bool lit)
        {
            Color32 c32 = color;
            var key = c32.r | (c32.g << 8) | (c32.b << 16) | (c32.a << 24);
            if (cache.TryGetValue(key, out var material))
            {
                return material;
            }

            material = new Material(shader) { name = (lit ? "Lit " : "Unlit ") + c32 };
            material.SetColor("_BaseColor", color);
            if (lit)
            {
                material.SetFloat("_Smoothness", 0.12f);
                material.SetFloat("_Metallic", 0f);
            }

            cache[key] = material;
            return material;
        }
    }
}
