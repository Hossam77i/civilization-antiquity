using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Tools.Editor
{
    /// <summary>
    /// Strips unused URP multi-compile shader keyword combinations (lightmaps, cluster/forward+,
    /// additional light shadows, decals, debug views, LOD crossfade) for fast, lean mobile IL2CPP builds.
    /// Preserves Main Light directional shadows, cascades, normal maps, instancing, and custom Nile shaders.
    /// </summary>
    public sealed class UrpMobileShaderStripper : IPreprocessShaders
    {
        public int callbackOrder => 100;

        private static readonly string[] UnusedKeywordNames =
        {
            "DEBUG_DISPLAY",
            "EDITOR_VISUALIZATION",
            "_ADDITIONAL_LIGHTS",
            "_ADDITIONAL_LIGHTS_VERTEX",
            "_ADDITIONAL_LIGHT_SHADOWS",
            "_CLUSTERED_RENDERING",
            "_FORWARD_PLUS",
            "LIGHTMAP_ON",
            "DIRLIGHTMAP_COMBINED",
            "DYNAMICLIGHTMAP_ON",
            "SHADOWS_SHADOWMASK",
            "LIGHTMAP_SHADOW_MIXING",
            "_MIXED_LIGHTING_SUBTRACTIVE",
            "_SCREEN_SPACE_OCCLUSION",
            "_DBUFFER_MRT1",
            "_DBUFFER_MRT2",
            "_DBUFFER_MRT3",
            "_LIGHT_LAYERS",
            "_LIGHT_COOKIES",
            "_REFLECTION_PROBE_BLENDING",
            "_REFLECTION_PROBE_BOX_PROJECTION",
            "_WRITE_RENDERING_LAYERS",
            "_DETAIL_MULX2",
            "_DETAIL_SCALED",
            "LOD_FADE_CROSSFADE",
            "_CASTING_PUNCTUAL_LIGHT_SHADOW",
            "_CLEARCOAT",
            "_CLEARCOATMAP",
            "_PARALLAXMAP",
            "_SPECULAR_SETUP",
            "_SPECGLOSSMAP",
            "DOTS_INSTANCING_ON",
            "USE_LEGACY_LIGHTMAPS",
            "_MAIN_LIGHT_SHADOWS_SCREEN",
            "_SHADOWS_SOFT_LOW",
            "_SHADOWS_SOFT_HIGH",
            "_SURFACE_TYPE_TRANSPARENT",
            "_ALPHAPREMULTIPLY_ON",
            "_ALPHAMODULATE_ON",
            "_GLOSSINESS_FROM_BASE_ALPHA",
            "_EMISSION",
            "_SPECULAR_COLOR",
            "_RECEIVE_SHADOWS_OFF"
        };

        private static ShaderKeyword[] _globalStripKeywords;

        private static ShaderKeyword[] GetGlobalKeywords()
        {
            if (_globalStripKeywords != null) return _globalStripKeywords;
            _globalStripKeywords = new ShaderKeyword[UnusedKeywordNames.Length];
            for (int i = 0; i < UnusedKeywordNames.Length; i++)
            {
                _globalStripKeywords[i] = new ShaderKeyword(UnusedKeywordNames[i]);
            }
            return _globalStripKeywords;
        }

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (shader == null || data == null || data.Count == 0) return;

            if (shader.name != null && shader.name.StartsWith("Custom/"))
                return;

            if (shader.name != null && shader.name.Contains("Particles"))
            {
                data.Clear();
                return;
            }

            var globals = GetGlobalKeywords();
            var locals = new ShaderKeyword[UnusedKeywordNames.Length];
            for (int k = 0; k < UnusedKeywordNames.Length; k++)
            {
                locals[k] = new ShaderKeyword(shader, UnusedKeywordNames[k]);
            }

            for (int i = data.Count - 1; i >= 0; i--)
            {
                var kset = data[i].shaderKeywordSet;
                bool remove = false;
                for (int k = 0; k < globals.Length; k++)
                {
                    if (kset.IsEnabled(globals[k]) || kset.IsEnabled(locals[k]))
                    {
                        remove = true;
                        break;
                    }
                }
                if (remove)
                {
                    data.RemoveAt(i);
                }
            }
        }
    }
}
