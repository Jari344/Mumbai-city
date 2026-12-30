using System.Collections.Generic;
using UnityEngine;

namespace Mumbai.Core
{
    /// <summary>
    /// Centralized URP-safe PBR material factory. Loads generated PBR textures from
    /// Assets/Resources/Textures/PBR and binds custom Mumbai URP shaders with fallback
    /// to Universal Render Pipeline/Lit so materials never render pink on any device.
    /// </summary>
    public static class MumbaiMaterialLibrary
    {
        private static readonly Dictionary<string, Material> _cache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Texture2D> _texCache = new Dictionary<string, Texture2D>();

        public static void ClearCache()
        {
            _cache.Clear();
            _texCache.Clear();
        }

        public static Texture2D LoadPbrTexture(string name)
        {
            if (_texCache.TryGetValue(name, out var cached) && cached != null) return cached;
            var tex = Resources.Load<Texture2D>($"Textures/PBR/{name}");
            _texCache[name] = tex;
            return tex;
        }

        public static Texture2D LoadUiTexture(string name)
        {
            string key = $"UI_{name}";
            if (_texCache.TryGetValue(key, out var cached) && cached != null) return cached;
            var tex = Resources.Load<Texture2D>($"Textures/UI/{name}");
            _texCache[key] = tex;
            return tex;
        }

        private static Shader FindShader(params string[] names)
        {
            foreach (var n in names)
            {
                var s = Shader.Find(n);
                if (s != null && s.isSupported) return s;
            }
            return Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        }

        public static Material GetLit(string key, Color color, float metallic = 0f, float smoothness = 0.45f,
            string albedoTex = null, string normalTex = null, string emissiveTex = null, Color? emissiveColor = null,
            Vector2? tiling = null, bool enableInstancing = true)
        {
            if (_cache.TryGetValue(key, out var existing) && existing != null) return existing;

            bool useCustomEmissive = emissiveTex != null || emissiveColor.HasValue;
            Shader shader = useCustomEmissive
                ? FindShader("Mumbai/EmissivePBR", "Universal Render Pipeline/Lit")
                : FindShader("Universal Render Pipeline/Lit", "Mumbai/EmissivePBR");

            var mat = new Material(shader) { name = key, enableInstancing = enableInstancing };

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            if (!string.IsNullOrEmpty(albedoTex))
            {
                var tex = LoadPbrTexture(albedoTex);
                if (tex != null)
                {
                    tex.wrapMode = TextureWrapMode.Repeat;
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                }
            }

            if (!string.IsNullOrEmpty(normalTex))
            {
                var norm = LoadPbrTexture(normalTex);
                if (norm != null && mat.HasProperty("_BumpMap"))
                {
                    norm.wrapMode = TextureWrapMode.Repeat;
                    mat.SetTexture("_BumpMap", norm);
                    mat.EnableKeyword("_NORMALMAP");
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 1.0f);
                }
            }

            if (!string.IsNullOrEmpty(emissiveTex))
            {
                var em = LoadPbrTexture(emissiveTex);
                if (em != null && mat.HasProperty("_EmissionMap"))
                {
                    em.wrapMode = TextureWrapMode.Repeat;
                    mat.SetTexture("_EmissionMap", em);
                    mat.EnableKeyword("_EMISSION");
                    Color ec = emissiveColor ?? new Color(1f, 0.85f, 0.65f, 1f);
                    if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", ec);
                }
            }
            else if (emissiveColor.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissiveColor.Value);
            }

            if (tiling.HasValue)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling.Value);
                if (mat.HasProperty("_MainTex")) mat.SetTextureScale("_MainTex", tiling.Value);
            }

            _cache[key] = mat;
            return mat;
        }

        public static Material GetRoadMaterial()
        {
            const string key = "Mat_MumbaiWetRoad";
            if (_cache.TryGetValue(key, out var existing) && existing != null) return existing;

            var shader = FindShader("Mumbai/WetRoad", "Universal Render Pipeline/Lit");
            var mat = new Material(shader) { name = key, enableInstancing = true };
            var albedo = LoadPbrTexture("Road_Asphalt_Albedo");
            var normal = LoadPbrTexture("Road_Asphalt_Normal");
            var mask = LoadPbrTexture("Road_Asphalt_Mask");

            if (albedo != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            }
            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (mask != null && mat.HasProperty("_MaskMap"))
                mat.SetTexture("_MaskMap", mask);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.45f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);

            _cache[key] = mat;
            return mat;
        }

        public static Material GetWaterMaterial()
        {
            const string key = "Mat_ArabianSea";
            if (_cache.TryGetValue(key, out var existing) && existing != null) return existing;

            var shader = FindShader("Mumbai/Water", "Universal Render Pipeline/Lit");
            var mat = new Material(shader) { name = key, enableInstancing = false };
            var norm = LoadPbrTexture("Water_Wave_Normal");
            if (norm != null && mat.HasProperty("_NormalMap")) mat.SetTexture("_NormalMap", norm);
            if (norm != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", norm);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (mat.HasProperty("_ShallowColor")) mat.SetColor("_ShallowColor", new Color(0.06f, 0.28f, 0.34f, 0.88f));
            if (mat.HasProperty("_DeepColor")) mat.SetColor("_DeepColor", new Color(0.02f, 0.08f, 0.14f, 0.96f));
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.04f, 0.16f, 0.24f, 0.92f));
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.92f);

            _cache[key] = mat;
            return mat;
        }

        public static Material GetClothMaterial(string key, Color color)
        {
            if (_cache.TryGetValue(key, out var existing) && existing != null)
            {
                if (existing.HasProperty("_BaseColor")) existing.SetColor("_BaseColor", color);
                return existing;
            }
            var shader = FindShader("Mumbai/Cloth", "Universal Render Pipeline/Lit");
            var mat = new Material(shader) { name = key, enableInstancing = false };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.18f);
            mat.doubleSidedGI = true;
            _cache[key] = mat;
            return mat;
        }

        public static Material GetGlassMaterial(string key, float tint = 0.45f)
        {
            if (_cache.TryGetValue(key, out var existing) && existing != null) return existing;
            var shader = FindShader("Universal Render Pipeline/Lit", "Standard");
            var mat = new Material(shader) { name = key, enableInstancing = true };
            float alpha = Mathf.Lerp(0.32f, 0.82f, tint);
            Color c = new Color(0.08f, 0.14f, 0.20f, alpha);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.25f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.94f);
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = 3000;
            }
            _cache[key] = mat;
            return mat;
        }

        public static Material CreateUniqueCarPaint(Color color, float metallic = 0.62f, float smoothness = 0.86f)
        {
            var shader = FindShader("Universal Render Pipeline/Lit", "Mumbai/EmissivePBR");
            var mat = new Material(shader) { name = "Mat_CarPaint_Unique", enableInstancing = false };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        public static Material CreateEmissiveUnlit(string key, Color color, float intensity = 2.0f)
        {
            if (_cache.TryGetValue(key, out var existing) && existing != null) return existing;
            var shader = FindShader("Universal Render Pipeline/Unlit", "Unlit/Color");
            var mat = new Material(shader) { name = key, enableInstancing = true };
            Color hdr = color * intensity;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", hdr);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", hdr);
            _cache[key] = mat;
            return mat;
        }
    }
}
