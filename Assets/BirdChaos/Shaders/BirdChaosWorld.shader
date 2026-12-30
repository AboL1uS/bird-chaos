Shader "BirdChaos/World"
{
    // Единый шейдер игры: цвет и номер материала записаны в вершинах, а рисунок
    // (кирпич, плитка, асфальт, перья, черепица) считается формулами. Текстуры не нужны.
    Properties
    {
        _Wind("Сила ветра", Range(0, 2)) = 1
        _Detail("Мелкие детали", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "BirdChaosWorld.hlsl"

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 ws = ApplyWind(TransformObjectToWorld(v.positionOS.xyz), v.data);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.uv = v.uv;
                o.data = v.data;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.vertexSH = SampleSHVertex(o.normalWS);
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                int m = (int)(i.data.x + 0.5);
                ShapeClip(m, i.uv);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 n = normalize(i.normalWS);
                // у листвы нормали «от центра кроны» — их не переворачиваем
                if (m != MAT_LEAF && !front) n = -n;

                Surf s = EvalSurface(i, n, v);

                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = s.normal;
                d.viewDirectionWS = v;
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                d.shadowCoord = ComputeScreenPos(TransformWorldToHClip(i.positionWS));
                #else
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                #endif
                d.fogCoord = i.fogFactor;
                d.bakedGI = SampleSHPixel(i.vertexSH, s.normal);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.shadowMask = half4(1, 1, 1, 1);

                SurfaceData sd = (SurfaceData)0;
                sd.albedo = s.albedo;
                sd.metallic = s.metallic;
                sd.smoothness = s.smooth;
                sd.occlusion = s.occlusion;
                sd.emission = s.emission;
                sd.normalTS = half3(0, 0, 1);
                sd.alpha = 1;

                half4 c = UniversalFragmentPBR(d, sd);

                if (s.translucency > 0)
                {
                    Light sun = GetMainLight(d.shadowCoord);
                    float back = saturate(dot(-s.normal, sun.direction)) * 0.8 + 0.2 * pow(saturate(dot(-v, sun.direction)), 4.0);
                    c.rgb += s.albedo * sun.color * back * s.translucency * lerp(0.25, 1.0, sun.shadowAttenuation);
                }
                // без вспышек: ограничиваем слишком яркие блики и отсекаем ошибочные значения
                c.rgb = min(max(c.rgb, 0), 4.0);
                if (any(isnan(c.rgb))) c.rgb = s.albedo;
                c.rgb = MixFog(c.rgb, i.fogFactor);
                return half4(c.rgb, 1);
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
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "BirdChaosWorld.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws = ApplyWind(TransformObjectToWorld(v.positionOS.xyz), v.data);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - ws);
                #else
                float3 l = _LightDirection;
                #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, l)));
                o.uv = v.uv;
                o.data = v.data;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                ShapeClip((int)(i.data.x + 0.5), i.uv);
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
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "BirdChaosWorld.hlsl"
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformWorldToHClip(ApplyWind(TransformObjectToWorld(v.positionOS.xyz), v.data));
                o.uv = v.uv;
                o.data = v.data;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                ShapeClip((int)(i.data.x + 0.5), i.uv);
                return i.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "BirdChaosWorld.hlsl"
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformWorldToHClip(ApplyWind(TransformObjectToWorld(v.positionOS.xyz), v.data));
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.data = v.data;
                return o;
            }
            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                int m = (int)(i.data.x + 0.5);
                ShapeClip(m, i.uv);
                float3 n = normalize(i.normalWS);
                if (m != MAT_LEAF && !front) n = -n;
                return half4(n, 0);
            }
            ENDHLSL
        }
    }
}
