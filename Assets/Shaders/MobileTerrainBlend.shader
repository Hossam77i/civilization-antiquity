Shader "Custom/MobileTerrainBlend"
{
    Properties
    {
        _Color ("Main Tint", Color) = (1, 1, 1, 1)
        _SandTex ("Sand Diffuse", 2D) = "white" {}
        _SiltTex ("Alluvial Silt Diffuse", 2D) = "white" {}
        _SoilTex ("Farm Soil Diffuse", 2D) = "white" {}
        _RockTex ("Sandstone Bedrock Diffuse", 2D) = "white" {}
        _GrassTex ("Fertile Grass Diffuse", 2D) = "white" {}
        _SandColor ("Desert Sand Color", Color) = (0.94, 0.84, 0.66, 1.0)
        _SiltColor ("Nile Alluvial Silt Color", Color) = (0.48, 0.38, 0.28, 1.0)
        _RockColor ("Plateau Bedrock Color", Color) = (0.76, 0.66, 0.54, 1.0)
        _FertileColor ("Vegetation Emerald Color", Color) = (0.44, 0.64, 0.34, 1.0)
        _TileScale ("World UV Tile Scale", Float) = 0.085
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 150

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
                float4 color        : COLOR;
                float2 uv           : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float4 color        : COLOR;
                float3 normalWS     : TEXCOORD0;
                float3 worldPos     : TEXCOORD1;
                float4 shadowCoord  : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_SandTex); SAMPLER(sampler_SandTex);
            TEXTURE2D(_SiltTex); SAMPLER(sampler_SiltTex);
            TEXTURE2D(_SoilTex); SAMPLER(sampler_SoilTex);
            TEXTURE2D(_RockTex); SAMPLER(sampler_RockTex);
            TEXTURE2D(_GrassTex); SAMPLER(sampler_GrassTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _SandColor;
                float4 _SiltColor;
                float4 _RockColor;
                float4 _FertileColor;
                float _TileScale;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.worldPos = posInputs.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.shadowCoord = GetShadowCoord(posInputs);
                output.color = input.color * _Color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 worldUV = input.worldPos.xz * _TileScale;
                float2 detailUV = input.worldPos.xz * (_TileScale * 2.7);

                half3 sandSample = SAMPLE_TEXTURE2D(_SandTex, sampler_SandTex, worldUV).rgb * 0.65 +
                                   SAMPLE_TEXTURE2D(_SandTex, sampler_SandTex, detailUV * 0.51 + 0.37).rgb * 0.35;
                half3 siltSample = SAMPLE_TEXTURE2D(_SiltTex, sampler_SiltTex, worldUV * 1.3).rgb;
                half3 soilSample = SAMPLE_TEXTURE2D(_SoilTex, sampler_SoilTex, worldUV * 1.4).rgb;
                half3 rockSample = SAMPLE_TEXTURE2D(_RockTex, sampler_RockTex, float2((input.worldPos.x + input.worldPos.z) * _TileScale, input.worldPos.y * _TileScale * 1.4)).rgb;
                half3 grassSample = SAMPLE_TEXTURE2D(_GrassTex, sampler_GrassTex, worldUV * 1.2).rgb;

                sandSample *= _SandColor.rgb * 1.15;
                siltSample *= _SiltColor.rgb * 1.45;
                soilSample *= half3(0.95, 0.88, 0.78);
                rockSample *= _RockColor.rgb * 1.25;
                grassSample *= _FertileColor.rgb * 1.35;

                // Vertex color biome hint: G > R indicates fertile delta/oasis, darker R indicates wet floodplain
                float vertGrass = saturate((input.color.g - input.color.r) * 3.5 + 0.15);
                float slope = 1.0 - saturate(input.normalWS.y);
                float rockFactor = smoothstep(0.18, 0.48, slope) + smoothstep(8.0, 22.0, input.worldPos.y) * 0.35;
                rockFactor = saturate(rockFactor);

                // Riverbed & floodplain zones (Nile valley centered around X = -42 + meander)
                float riverX = -42.0 + sin(input.worldPos.z * 0.014) * 14.0;
                float riverDist = abs(input.worldPos.x - riverX);
                float wetBank = saturate(1.0 - smoothstep(14.0, 26.0, riverDist)) * saturate(1.0 - smoothstep(0.5, 4.0, input.worldPos.y));
                float floodplain = saturate(1.0 - smoothstep(20.0, 105.0, riverDist)) * saturate(1.0 - smoothstep(2.0, 9.0, input.worldPos.y));
                float isDelta = saturate((input.worldPos.z - 520.0) * 0.015);
                float isFayum = saturate(1.0 - length(input.worldPos.xz - float2(-115.0, 420.0)) * 0.013);
                float isByblos = saturate(1.0 - length(input.worldPos.xz - float2(350.0, 1000.0)) * 0.012);
                float isTimna = saturate(1.0 - length(input.worldPos.xz - float2(250.0, 500.0)) * 0.014);

                // Packed limestone/dirt avenues in Thebes (0,0) and Memphis (12,485)
                float distCity = length(input.worldPos.xz - float2(0.0, 0.0));
                float distMemphis = length(input.worldPos.xz - float2(12.0, 485.0));
                float cityPlaza = saturate(1.0 - smoothstep(26.0, 62.0, min(distCity, distMemphis))) * saturate(1.0 - slope * 3.0);

                half3 col = sandSample;
                col = lerp(col, soilSample, floodplain * 0.78);
                col = lerp(col, grassSample, saturate(floodplain * 0.38 + isDelta * 0.72 + isFayum * 0.78 + isByblos * 0.42 + vertGrass * 0.25));
                col = lerp(col, siltSample * 0.78, wetBank * 0.85);
                col = lerp(col, rockSample * half3(1.05, 0.78, 0.64), saturate(rockFactor + isTimna * 0.62));
                col = lerp(col, lerp(sandSample, rockSample, 0.45) * half3(0.95, 0.90, 0.80), cityPlaza * 0.55);

                // Shoreline damp specular glint
                float shorelineWet = saturate(1.0 - smoothstep(-1.0, 2.2, input.worldPos.y)) * wetBank;

                // Lighting + URP Shadows
                Light mainLight = GetMainLight(input.shadowCoord);
                half shadowAtten = lerp(0.45, 1.0, mainLight.shadowAttenuation * mainLight.distanceAttenuation);
                half3 N = normalize(input.normalWS);
                half NdotL = saturate(dot(N, mainLight.direction) * 0.7 + 0.3) * shadowAtten;

                half3 groundBounce = half3(0.42, 0.34, 0.25);
                half3 skyDome = half3(0.32, 0.38, 0.48);
                half3 ambient = lerp(groundBounce, skyDome, N.y * 0.5 + 0.5);

                half3 viewDir = normalize(GetCameraPositionWS() - input.worldPos);
                half3 halfDir = normalize(mainLight.direction + viewDir);
                half wetSpec = pow(max(0.0, dot(N, halfDir)), 32.0) * shorelineWet * 0.45;

                half3 lit = col * (mainLight.color * NdotL + ambient) + mainLight.color * wetSpec * shadowAtten;

                // Subtle Nile valley horizon haze at long range
                float camDist = length(GetCameraPositionWS() - input.worldPos);
                float hazeFactor = smoothstep(260.0, 900.0, camDist);
                half3 skyHaze = (input.worldPos.z > 500.0) ? half3(0.70, 0.82, 0.92) : half3(0.84, 0.77, 0.65);
                lit = lerp(lit, skyHaze, hazeFactor * 0.68);

                return half4(lit, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings ShadowVert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                return o;
            }
            half4 ShadowFrag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings DepthVert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return o;
            }
            half4 DepthFrag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
