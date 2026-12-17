Shader "Custom/MobileNileWater"
{
    Properties
    {
        _Color ("Water Color", Color) = (0.14, 0.44, 0.56, 0.90)
        _ShallowColor ("Shallow Bank Color", Color) = (0.24, 0.58, 0.56, 0.78)
        _DeepColor ("Deep Channel Color", Color) = (0.06, 0.22, 0.36, 0.95)
        _FloodColor ("Akhet Silt Flood Color", Color) = (0.36, 0.29, 0.20, 0.90)
        _FoamColor ("Shoreline Foam Color", Color) = (0.86, 0.92, 0.92, 0.75)
        _NormalMap ("Water Ripple Normal", 2D) = "bump" {}
        _WaveSpeed ("Flow Speed", Float) = 0.85
        _WaveFrequency ("Wave Frequency", Float) = 0.25
        _WaveAmplitude ("Wave Amplitude", Float) = 0.08
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        LOD 150
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
                float2 uv           : TEXCOORD0;
                float4 color        : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float2 uv           : TEXCOORD0;
                float4 color        : COLOR;
                float3 worldPos     : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _FloodColor;
                float4 _FoamColor;
                float _WaveSpeed;
                float _WaveFrequency;
                float _WaveAmplitude;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 worldBase = TransformObjectToWorld(input.positionOS.xyz);
                float flowTime = _Time.y * _WaveSpeed;
                float wave = sin(worldBase.x * _WaveFrequency + flowTime) * cos(worldBase.z * _WaveFrequency * 0.7 - flowTime * 0.9);
                float3 pos = input.positionOS.xyz + float3(0.0, wave * _WaveAmplitude, 0.0);

                output.positionCS = TransformObjectToHClip(pos);
                output.worldPos = TransformObjectToWorld(pos);
                output.uv = input.uv;
                output.color = (dot(input.color.rgb, input.color.rgb) > 0.01) ? input.color : half4(1, 1, 1, 1);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float bankDistance = saturate(1.0 - abs(input.uv.y - 0.5) * 2.0);
                float depthFactor = smoothstep(0.06, 0.72, bankDistance);

                float flowTime = _Time.y * _WaveSpeed;
                float2 uv1 = input.worldPos.xz * 0.06 + float2(0.015, -0.09) * flowTime;
                float2 uv2 = input.worldPos.xz * 0.11 + float2(-0.02, -0.14) * flowTime;

                half3 n1 = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv1), 0.45);
                half3 n2 = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv2), 0.35);
                half3 rippleWS = normalize(half3(n1.x + n2.x, 1.0, n1.y + n2.y));

                half3 baseWater = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthFactor);
                baseWater = lerp(baseWater, _FloodColor.rgb, saturate(1.0 - input.color.b) * 0.45) * _Color.rgb * 1.45;

                // Subtle caustics & shoreline foam fringe
                float shoreFringe = smoothstep(0.01, 0.05, bankDistance) * (1.0 - smoothstep(0.05, 0.14, bankDistance));
                float rippleFoam = saturate(sin(input.worldPos.z * 0.7 - flowTime * 3.0 + n1.x * 4.0) * 0.5 + 0.5);
                half3 foam = _FoamColor.rgb * shoreFringe * rippleFoam * 0.42;

                Light mainLight = GetMainLight();
                half NdotL = saturate(dot(rippleWS, mainLight.direction) * 0.55 + 0.45);
                half3 ambient = half3(0.32, 0.44, 0.52);

                half3 viewDir = normalize(GetCameraPositionWS() - input.worldPos);
                half3 halfDir = normalize(mainLight.direction + viewDir);
                half spec = pow(max(0.0, dot(rippleWS, halfDir)), 48.0) * 0.42;
                half fresnel = pow(1.0 - saturate(dot(viewDir, rippleWS)), 3.2) * 0.38;
                half3 skyRefl = half3(0.66, 0.82, 0.94);

                half3 col = baseWater * (mainLight.color * NdotL + ambient) + mainLight.color * spec + skyRefl * fresnel + foam * 0.35;

                float camDist = length(GetCameraPositionWS() - input.worldPos);
                float hazeFactor = smoothstep(260.0, 900.0, camDist);
                half3 skyHaze = (input.worldPos.z > 500.0) ? half3(0.70, 0.82, 0.92) : half3(0.84, 0.77, 0.65);
                col = lerp(col, skyHaze, hazeFactor * 0.68);

                half alpha = lerp(0.66, 0.94, depthFactor) * _Color.a;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
