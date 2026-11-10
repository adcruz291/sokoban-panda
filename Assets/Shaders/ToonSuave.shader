// Sombreado cozy estilo Animal Crossing: rampa suave, sombras tintadas en frío (nunca negras), farolillos (luces
// adicionales, Forward+), brillo de borde, patrón procedural en suelos (hierba/florecitas, piedritas, nieve) y niebla.
// Compatible con el SRP Batcher.
Shader "Sokoban/ToonSuave"
{
    Properties
    {
        [MainTexture] _BaseMap ("Textura", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        [HDR] _EmissionColor ("Emisión", Color) = (0, 0, 0, 0)
        _TonoSombra ("Tono de la sombra", Color) = (0.6, 0.66, 0.92, 1)
        _Patron ("Patrón de suelo (0 liso, 1 hierba, 2 piedritas, 3 nieve)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _EmissionColor;
            half4 _TonoSombra;
            float _Patron;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            Varyings vert(Attributes a)
            {
                UNITY_SETUP_INSTANCE_ID(a);
                Varyings v;
                v.positionWS = TransformObjectToWorld(a.positionOS.xyz);
                v.positionCS = TransformWorldToHClip(v.positionWS);
                v.normalWS = TransformObjectToWorldNormal(a.normalOS);
                v.uv = TRANSFORM_TEX(a.uv, _BaseMap);
                v.fog = ComputeFogFactor(v.positionCS.z);
                return v;
            }

            // Dos escalones suaves: sombra, medio y luz, con transiciones amplias (cozy, no cel-shading duro).
            half Rampa(half x) { return smoothstep(0.0, 0.22, x) * 0.5 + smoothstep(0.32, 0.65, x) * 0.5; }

            float Azar(float2 c) { return frac(sin(dot(c, float2(127.1, 311.7))) * 43758.5453); }

            // Manchitas por celda del mundo (3 por metro) solo en caras que miran hacia arriba.
            half3 Patron(float3 p, half3 albedo, float3 n)
            {
                if (_Patron < 0.5) return albedo;
                float2 q = p.xz * 3.0, celda = floor(q), f = frac(q);
                float h = Azar(celda), h2 = Azar(celda + 17.3);
                float d = distance(f, float2(Azar(celda + 3.1), Azar(celda + 7.7)) * 0.6 + 0.2);
                half3 c = albedo * (0.96 + 0.08 * Azar(floor(p.xz * 0.7))); // variación amplia y suave
                if (_Patron < 1.5)
                {
                    if (h < 0.35 && d < 0.12) c *= 0.86; // matas de hierba
                    else if (h > 0.95 && d < 0.09) c = h2 < 0.33 ? half3(1, 1, 0.95) : h2 < 0.66 ? half3(1, 0.72, 0.8) : half3(1, 0.92, 0.5); // florecitas
                }
                else if (_Patron < 2.5) { if (h < 0.4 && d < 0.13) c = lerp(c, half3(0.86, 0.84, 0.8), 0.7); }
                else if (h > 0.85 && d < 0.05) c *= 1.25; // brillos de nieve
                return lerp(albedo, c, saturate((n.y - 0.6) * 5));
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                float3 n = normalize(i.normalWS);
                Light sol = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                albedo = Patron(i.positionWS, albedo, n);
                half luz = Rampa(saturate(dot(n, sol.direction)) * sol.shadowAttenuation);
                half3 color = albedo * (SampleSH(n) * 0.6 + sol.color * lerp(_TonoSombra.rgb * 0.45, half3(1, 1, 1), luz));

                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint cantidad = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(cantidad)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                    color += albedo * l.color * Rampa(saturate(dot(n, l.direction)) * l.distanceAttenuation * l.shadowAttenuation);
                LIGHT_LOOP_END
                #endif

                half borde = pow(1 - saturate(dot(n, GetWorldSpaceNormalizeViewDir(i.positionWS))), 4);
                color += albedo * borde * 0.18 + _EmissionColor.rgb;
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };

            float4 vert(Attributes a) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(a);
                float3 p = TransformObjectToWorld(a.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(a.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 dir = normalize(_LightPosition - p);
                #else
                float3 dir = _LightDirection;
                #endif
                float4 c = TransformWorldToHClip(ApplyShadowBias(p, n, dir));
                #if UNITY_REVERSED_Z
                c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
                #else
                c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return c;
            }

            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(Attributes a) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(a);
                return TransformObjectToHClip(a.positionOS.xyz);
            }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
