Shader "Custom/LabSurface"
{
    Properties
    {
        _Portal("Portal surface", Float) = 0
        _Hover("Portal hover", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Portal;
                float _Hover;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 p : TEXCOORD0;
                float3 normal : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.p = _Portal > 0.5 ? v.positionOS.xyz : world;
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p = i.p.xz;
                if (_Portal > 0.5)
                {
                    // Recessed red lumen with a raised rim and a separate cyan selection ring.
                    float r = length(p)*2.0;
                    float aa = max(0.004, fwidth(r));
                    half facing = saturate(0.55h + i.normal.y*0.52h - i.normal.x*0.2h);
                    half3 ring = lerp(half3(0.07,0.017,0.026),half3(0.81,0.132,0.094),facing);
                    half3 inner = lerp(half3(0.034,0.003,0.011),half3(0.31,0.018,0.026),smoothstep(0.12,0.64,r));
                    half3 col = lerp(inner,ring,smoothstep(0.58-aa,0.61+aa,r));
                    col += half3(0.45,0.15,0.12)*(1.0-smoothstep(0.0,0.052,abs(r-0.625)))*facing;
                    col = lerp(col,half3(0.011,0.039,0.066),smoothstep(0.79,0.82,r));
                    half band = 1.0-smoothstep(0.019,0.022+aa,abs(r-0.90));
                    col += half3(0.12,1.1,1.2)*(band+0.15*smoothstep(0.82,1.0,r))*(1.0+_Hover);
                    return half4(col,1);
                }
                float2 delta = max(fwidth(p),0.0001);
                float2 grid = abs(frac(p-0.5)-0.5)/delta;
                half thin = 1.0-smoothstep(0.0,1.0,min(grid.x,grid.y));
                half fade = 1.0-smoothstep(4.0,13.0,length(p));
                float2 toEntry = p-float2(1.36,2.76);
                float d = length(toEntry);
                half3 base = half3(0.008,0.024,0.044);
                if (abs(i.normal.y)<0.5)
                    return half4(lerp(base,half3(0.0037,0.0144,0.0296),smoothstep(0,2.8,i.p.y)),1);
                base += half3(0.015,0.034,0.047)*fade;
                base += half3(0.027,0.071,0.089)*thin*fade;
                half circle = 1.0-smoothstep(0.008,0.016+max(delta.x,delta.y),abs(d-0.65));
                base += half3(0.011,0.233,0.231)*(circle*0.82 + 0.52*rcp(1.0+3.2*d*d));
                return half4(base,1);
            }
            ENDHLSL
        }
    }
}
