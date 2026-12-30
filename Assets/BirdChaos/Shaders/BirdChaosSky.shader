Shader "BirdChaos/Sky"
{
    Properties
    {
        _Zenith("Верх неба", Color) = (0.16, 0.38, 0.74, 1)
        _Horizon("Горизонт", Color) = (0.74, 0.86, 0.95, 1)
        _Ground("Низ", Color) = (0.68, 0.79, 0.88, 1)
        _SunColor("Солнце", Color) = (1, 0.90, 0.72, 1)
        _Cover("Облачность", Range(0, 1)) = 0.5
        _Speed("Скорость облаков", Range(0, 0.1)) = 0.012
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Zenith, _Horizon, _Ground, _SunColor;
            float _Cover, _Speed;
            CBUFFER_END
            struct A { float4 p : POSITION; };
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V Vert(A a) { V o; o.cs = TransformObjectToHClip(a.p.xyz); o.d = a.p.xyz; return o; }

            float H(float2 p) { float3 q = frac(float3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float N(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * f * (f * (f * 6 - 15) + 10);
                return lerp(lerp(H(i), H(i + float2(1, 0)), f.x), lerp(H(i + float2(0, 1)), H(i + float2(1, 1)), f.x), f.y);
            }
            float F(float2 p)
            {
                float s = 0, a = 0.5;
                for (int i = 0; i < 6; i++) { s += a * N(p); p = float2(p.x * 1.62 + p.y * 1.18, p.y * 1.62 - p.x * 1.18) + 11.3; a *= 0.5; }
                return s;
            }

            half4 Frag(V i) : SV_Target
            {
                float3 d = normalize(i.d);
                float3 sun = normalize(_MainLightPosition.xyz);
                float h = saturate(d.y);
                float3 c = lerp(_Horizon.rgb, _Zenith.rgb, 1.0 - pow(1.0 - h, 3.2));
                float sd = saturate(dot(d, sun));
                c += _SunColor.rgb * (pow(sd, 6.0) * 0.12 + pow(sd, 60.0) * 0.25);
                float disc = smoothstep(0.99935, 0.99975, dot(d, sun));

                if (d.y > 0.01)
                {
                    float2 p = d.xz / (d.y + 0.12) * 1.15 + _Time.y * _Speed;
                    float base = F(p);
                    float dens = smoothstep(1.0 - _Cover - 0.06, 1.0 - _Cover + 0.24, base);
                    float toSun = F(p + sun.xz * 0.16);
                    float light = saturate(0.62 + (base - toSun) * 2.6);
                    float3 cc = lerp(float3(0.58, 0.66, 0.78), float3(1.06, 1.03, 0.98), light);
                    cc += _SunColor.rgb * pow(sd, 10.0) * 0.35 * (1.0 - dens * 0.5);
                    float fade = smoothstep(0.02, 0.20, d.y);
                    c = lerp(c, cc, dens * 0.92 * fade);
                    disc *= 1.0 - dens;
                }
                c += disc * _SunColor.rgb * 9.0;
                c = lerp(c, _Ground.rgb, smoothstep(0.0, -0.08, d.y));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
