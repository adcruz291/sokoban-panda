// Skybox procedural estilizado: degradado cenit → horizonte, disco de sol con halo y nubes de bordes nítidos.
Shader "Sokoban/CieloEstilizado"
{
    Properties
    {
        _ColorCenit ("Cenit", Color) = (0.25, 0.52, 0.86, 1)
        _ColorHorizonte ("Horizonte", Color) = (0.98, 0.82, 0.68, 1)
        _ColorAbajo ("Bajo el horizonte", Color) = (0.66, 0.77, 0.84, 1)
        _ColorSol ("Sol", Color) = (1, 0.93, 0.75, 1)
        _DirSol ("Dirección del sol", Vector) = (0.4, 0.55, 0.6, 0)
        _TamanoSol ("Tamaño del sol", Range(0.001, 0.05)) = 0.012
        _ColorNubes ("Nubes", Color) = (1, 1, 1, 1)
        _Cobertura ("Cobertura de nubes", Range(0.3, 0.8)) = 0.56
        _EscalaNubes ("Escala de nubes", Float) = 1.6
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _ColorCenit, _ColorHorizonte, _ColorAbajo, _ColorSol, _DirSol, _ColorNubes;
            float _TamanoSol, _Cobertura, _EscalaNubes;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Ruido(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float v = 0, a = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    v += a * Ruido(p);
                    p *= 2.03;
                    a *= 0.5;
                }
                return v;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                float3 col = h >= 0
                    ? lerp(_ColorHorizonte.rgb, _ColorCenit.rgb, pow(saturate(h), 0.45))
                    : lerp(_ColorHorizonte.rgb, _ColorAbajo.rgb, saturate(-h * 5));

                float s = dot(d, normalize(_DirSol.xyz));
                col += _ColorSol.rgb * (smoothstep(1 - _TamanoSol, 1 - _TamanoSol * 0.6, s) + 0.35 * pow(saturate(s), 24));

                if (h > 0.01)
                {
                    float2 uv = d.xz / (h + 0.12) * _EscalaNubes + _Time.y * 0.01;
                    float n = Fbm(uv);
                    float nube = smoothstep(_Cobertura, _Cobertura + 0.03, n) * smoothstep(0.01, 0.2, h); // bordes nítidos: estilo toon
                    float sombra = smoothstep(_Cobertura + 0.03, _Cobertura + 0.15, n);
                    col = lerp(col, lerp(_ColorNubes.rgb, _ColorNubes.rgb * 0.85, sombra), nube * 0.92);
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
