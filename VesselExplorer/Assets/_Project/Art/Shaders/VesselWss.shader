Shader "Custom/VesselWss"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1,1,1,1)
        [MainTexture] _BaseMap("Endothelial cells", 2D) = "white" {}
        [HDR] _EmissionColor("Selection light", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            Name "VesselSurface"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
                float4 _EmissionColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tone : TEXCOORD1;
                half3 stress : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = input.positionOS.xyz;
                float3 world = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(world);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                // Approximate the three tube lights at z = 10, 28 and 46 in object space.
                float dz = min(abs(p.z-10.0), min(abs(p.z-28.0), abs(p.z-46.0)));
                half axial = rcp(1.0 + 0.055 * dz * dz);
                half upper = saturate(0.5 + p.y * 0.19);
                half oblique = saturate(0.50 + p.x*0.11 + p.y*0.08);
                half illumination = 0.42h + 0.24h*upper + axial*(0.18h + 0.28h*oblique);
                half depth = smoothstep(7.0, 34.0, distance(GetCameraPositionWS(), world));
                o.tone = half4(illumination * lerp(half3(0.92,0.78,0.84), half3(1.06,1.0,0.96), axial), depth);
                o.stress = input.color.rgb;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 tissue = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half3 col = tissue * input.tone.rgb;
                col = lerp(col, half3(0.086h,0.012h,0.018h), input.tone.a * 0.70h);
                // Preserve the CPU heat map. Boost warm hotspots over the red tissue.
                half heat = saturate((input.stress.r - input.stress.b - 0.04h) * 1.35h);
                col = lerp(col * input.stress, input.stress * (0.52h + 0.46h*tissue.r), heat * 0.72h);
                return half4(col + _EmissionColor.rgb * 0.24h, 1.0h);
            }
            ENDHLSL
        }
    }
}
