using System.Collections.Generic;
using UnityEngine;

namespace ApexCab.Core
{
    /// <summary>
    /// Creates URP-Lit or Built-in Standard PBR materials safely at runtime so no pink shaders ever occur.
    /// </summary>
    public static class MaterialFactory
    {
        private static Shader _cachedLitShader;
        private static readonly Dictionary<string, Texture2D> _texCache = new Dictionary<string, Texture2D>();

        public static Shader LitShader
        {
            get
            {
                if (_cachedLitShader == null)
                {
                    _cachedLitShader = Shader.Find("Universal Render Pipeline/Lit");
                    if (_cachedLitShader == null) _cachedLitShader = Shader.Find("Standard");
                    if (_cachedLitShader == null) _cachedLitShader = Shader.Find("Diffuse");
                }
                return _cachedLitShader;
            }
        }

        public static Texture2D LoadTexture(string resourceName)
        {
            if (string.IsNullOrEmpty(resourceName)) return null;
            if (_texCache.TryGetValue(resourceName, out var cached)) return cached;
            var tex = Resources.Load<Texture2D>("Textures/" + resourceName);
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Repeat;
                tex.anisoLevel = 8;
            }
            _texCache[resourceName] = tex;
            return tex;
        }

        public static Material CreatePbr(
            string name,
            Color baseColor,
            float metallic = 0.0f,
            float smoothness = 0.45f,
            string albedoTex = null,
            string normalTex = null,
            string emissionTex = null,
            Color? emissionColor = null,
            Vector2? tiling = null)
        {
            var mat = new Material(LitShader) { name = name };
            bool isUrp = LitShader != null && LitShader.name.Contains("Universal Render Pipeline");

            if (isUrp)
            {
                mat.SetColor("_BaseColor", baseColor);
                mat.SetFloat("_Metallic", metallic);
                mat.SetFloat("_Smoothness", smoothness);
            }
            else
            {
                mat.color = baseColor;
                mat.SetFloat("_Metallic", metallic);
                mat.SetFloat("_Glossiness", smoothness);
            }

            Vector2 tile = tiling ?? Vector2.one;

            if (!string.IsNullOrEmpty(albedoTex))
            {
                var tex = LoadTexture(albedoTex);
                if (tex != null)
                {
                    if (isUrp)
                    {
                        mat.SetTexture("_BaseMap", tex);
                        mat.SetTextureScale("_BaseMap", tile);
                    }
                    else
                    {
                        mat.mainTexture = tex;
                        mat.mainTextureScale = tile;
                    }
                }
            }

            if (!string.IsNullOrEmpty(normalTex))
            {
                var ntex = LoadTexture(normalTex);
                if (ntex != null)
                {
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetTexture("_BumpMap", ntex);
                    mat.SetFloat("_BumpScale", 0.75f);
                    mat.SetTextureScale("_BumpMap", tile);
                }
            }

            if (!string.IsNullOrEmpty(emissionTex) || emissionColor.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                if (!string.IsNullOrEmpty(emissionTex))
                {
                    var etex = LoadTexture(emissionTex);
                    if (etex != null)
                    {
                        mat.SetTexture("_EmissionMap", etex);
                        mat.SetTextureScale("_EmissionMap", tile);
                    }
                }
                mat.SetColor("_EmissionColor", emissionColor ?? Color.white);
            }

            return mat;
        }

        public static Material CreateEmissive(string name, Color color, float intensity = 2.4f)
        {
            return CreatePbr(name, color, 0.05f, 0.75f, null, null, null, color * intensity);
        }

        public static Material CreateTransparentGlow(string name, Color color)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Sprites/Default");
            var mat = new Material(s) { name = name };
            if (s != null && s.name.Contains("Universal Render Pipeline"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
                mat.SetColor("_BaseColor", color);
            }
            else
            {
                mat.color = color;
            }
            return mat;
        }
    }
}
