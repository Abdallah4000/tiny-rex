// Tiny Rex toon shader (URP, forward).
// - 2–3 step lighting: shadow band tinted with _ShadowTint (purple-ish, never grey), soft mid band, lit band.
// - Real main-light shadows (stepped so they read as soft cartoon shadows), soft rim light.
// - Ambient light from two global colours set by TownAtmosphere (_TinyRexAmbientSky / _TinyRexAmbientGround).
// - Vertex colours multiply the base colour, so one material can colour a whole prop and props batch together.
// - Optional inverted-hull outline (pass "Outline", enable with Material.SetShaderPassEnabled("SRPDefaultUnlit", true)).
// - Optional dithered wall fade (_WALL_FADE keyword) driven by the global _TinyRexWallFade (camera zoom).
// - SRP Batcher compatible, GPU instancing.
Shader "Tiny Rex/Toon"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _BaseMap ("Base Map (imported models)", 2D) = "white" {}
        [Toggle(_IGNORE_VERTEX_COLOR)] _IgnoreVertexColor ("Ignore Vertex Colors (imported models)", Float) = 0
        _ShadowTint ("Shadow Tint", Color) = (0.60, 0.55, 0.82, 1)
        _ShadowThreshold ("Shadow Threshold", Range(-1, 1)) = 0.02
        _MidThreshold ("Mid Tone Threshold", Range(-1, 1)) = 0.45
        _MidStrength ("Mid Tone Darkening", Range(0, 1)) = 0.12
        _Softness ("Band Softness", Range(0.001, 0.5)) = 0.05
        _AmbientStrength ("Ambient Strength", Range(0, 2)) = 0.35
        _RimColor ("Rim Color", Color) = (1, 0.96, 0.88, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.12
        _RimPower ("Rim Power", Range(0.5, 8)) = 3.5
        _EmissionStrength ("Emission Strength", Range(0, 4)) = 0
        _OutlineColor ("Outline Color", Color) = (0.24, 0.18, 0.30, 1)
        _OutlineWidth ("Outline Width", Range(0, 0.2)) = 0.03
        _WallFadeAmount ("Wall Fade Strength", Range(0, 1)) = 0.85
        [Toggle(_WALL_FADE)] _WallFade ("Hologram When Camera Zooms In (walls)", Float) = 0
        _HoloColor ("Hologram Colour", Color) = (0.62, 0.86, 1, 1)
        _HoloAlpha ("Hologram Opacity", Range(0, 1)) = 0.22
        [HideInInspector] _SrcBlend ("Src Blend", Float) = 1
        [HideInInspector] _DstBlend ("Dst Blend", Float) = 0
        [HideInInspector] _ZWrite ("ZWrite", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadowTint;
            half _ShadowThreshold;
            half _MidThreshold;
            half _MidStrength;
            half _Softness;
            half _AmbientStrength;
            half4 _RimColor;
            half _RimStrength;
            half _RimPower;
            half _EmissionStrength;
            half4 _OutlineColor;
            half _OutlineWidth;
            half _WallFadeAmount;
            half4 _HoloColor;
            half _HoloAlpha;
        CBUFFER_END

        // Globals (set from C#).
        half4 _TinyRexAmbientSky;
        half4 _TinyRexAmbientGround;
        half _TinyRexWallFade;
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _WALL_FADE
            #pragma shader_feature_local_fragment _IGNORE_VERTEX_COLOR

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                half fogCoord : TEXCOORD2;
                float2 uv : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fogCoord = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                // Vertex colours are authored in sRGB (palette hex values) but Unity does not convert them in
                // Linear colour space, so convert here; otherwise every colour looks washed out.
            #if defined(_IGNORE_VERTEX_COLOR)
                half3 vertexColor = 1; // imported models: colour comes from the texture / material colour
            #else
                half3 vertexColor = i.color.rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                vertexColor = SRGBToLinear(vertexColor);
                #endif
            #endif
                half3 albedo = _BaseColor.rgb * vertexColor * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                float3 n = normalize(i.normalWS);

                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float ndl = dot(n, light.direction);
                float bandLit = smoothstep(_ShadowThreshold - _Softness, _ShadowThreshold + _Softness, ndl);
                float bandShadow = smoothstep(0.35, 0.65, light.shadowAttenuation);
                float lit = bandLit * bandShadow;
                float mid = smoothstep(_MidThreshold - _Softness, _MidThreshold + _Softness, ndl);

                // Ambient only fills the shadow side, so lit surfaces never go past their palette colour.
                half3 ambient = lerp(_TinyRexAmbientGround.rgb, _TinyRexAmbientSky.rgb, n.y * 0.5 + 0.5);
                half3 shadowCol = albedo * saturate(_ShadowTint.rgb + ambient * _AmbientStrength);
                half3 litCol = albedo * light.color * (1.0 - _MidStrength * (1.0 - mid));
                half3 col = lerp(shadowCol, litCol, lit);

                float3 viewDir = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float rim = pow(1.0 - saturate(dot(viewDir, n)), _RimPower) * _RimStrength * lit;
                col += _RimColor.rgb * rim;
                col += albedo * _EmissionStrength;

                half alpha = 1;
            #if defined(_WALL_FADE)
                // Hologram: as the camera zooms in, walls turn into see-through glass tinted with their own
                // colour, with a glowing fresnel edge and slow scan lines (the material blends with alpha).
                half fade = saturate(_TinyRexWallFade * _WallFadeAmount);
                half fres = pow(1.0 - saturate(abs(dot(viewDir, n))), 2.0);
                half scan = 0.5 + 0.5 * sin(i.positionWS.y * 26.0 - _Time.y * 2.2);
                half3 holo = lerp(albedo, _HoloColor.rgb, 0.55) + _HoloColor.rgb * (fres * 0.6 + scan * 0.1);
                col = lerp(col, holo, fade);
                alpha = lerp(1.0, saturate(_HoloAlpha + fres * 0.45 + scan * 0.08), fade);
            #endif
                col = MixFog(col, i.fogCoord);
                return half4(col, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings OutlineVert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(positionWS + normalWS * _OutlineWidth);
                return o;
            }

            half4 OutlineFrag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                return _OutlineColor;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowVert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
            #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 lightDir = normalize(_LightPosition - positionWS);
            #else
                float3 lightDir = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.positionCS = positionCS;
                return o;
            }

            half4 ShadowFrag(Varyings i) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthVert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }

            half DepthFrag(Varyings i) : SV_Target
            {
                return i.positionCS.z;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
