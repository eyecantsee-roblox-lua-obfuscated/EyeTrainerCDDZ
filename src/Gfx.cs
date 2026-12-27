using System.Collections.Generic;
using UnityEngine;

namespace CDDZTrainer
{
    /// <summary>
    /// Shared visuals helpers. Materials are cached per colour (one material per colour for the whole
    /// mod instead of a new one per object) and destroyed in Cleanup().
    /// </summary>
    internal static class Gfx
    {
        static readonly Dictionary<int, Material> materials = new Dictionary<int, Material>();
        static Shader shader;
        static bool shaderSearched;
        static Texture2D flake;

        static Shader FindShader()
        {
            if (shaderSearched) return shader;
            shaderSearched = true;
            string[] names = { "Universal Render Pipeline/Unlit", "Unlit/Color", "Sprites/Default", "Standard" };
            foreach (string n in names)
            {
                Shader s = Shader.Find(n);
                if (s != null) { shader = s; break; }
            }
            return shader;
        }

        public static Material GetMaterial(Color color, Material fallbackSource)
        {
            Color32 c = color;
            int key = c.r | (c.g << 8) | (c.b << 16) | (c.a << 24);

            Material m;
            if (materials.TryGetValue(key, out m) && m != null) return m;

            Shader s = FindShader();
            if (s != null) m = new Material(s);
            else if (fallbackSource != null) m = new Material(fallbackSource);
            else return null;

            m.color = color;
            materials[key] = m;
            return m;
        }

        public static void Paint(GameObject go, Color color)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r == null) return;

            Material m = GetMaterial(color, r.sharedMaterial);
            if (m != null) r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>A collider-free primitive (visual only, can never block shots or movement).</summary>
        public static GameObject Part(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Collider col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);

            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            Paint(go, color);
            return go;
        }

        /// <summary>A non-collider-free primitive (world object, can block shots or movement).</summary>
        public static GameObject UnusedPart(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);

            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            Paint(go, color);
            return go;
        }

        /// <summary>Soft round white dot, used for snowflakes (world and menu).</summary>
        public static Texture2D FlakeTexture()
        {
            if (flake != null) return flake;

            const int size = 16;
            flake = new Texture2D(size, size, TextureFormat.RGBA32, false);
            flake.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - 7.5f) / 7.5f;
                    float dy = (y - 7.5f) / 7.5f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    flake.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Sqrt(a)));
                }
            }
            flake.Apply();
            return flake;
        }

        public static void Cleanup()
        {
            foreach (KeyValuePair<int, Material> kv in materials)
            {
                if (kv.Value != null) UnityEngine.Object.Destroy(kv.Value);
            }
            materials.Clear();

            if (flake != null) UnityEngine.Object.Destroy(flake);
            flake = null;
            shaderSearched = false;
            shader = null;
        }
    }
}