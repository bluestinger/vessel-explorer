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
                half3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tone : TEXCOORD1;
                half4 stressAndGlint : TEXCOORD2;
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
                // Vary the direction of cell rows along the lumen, keeping the UV seam closed.
                float wave = sin(1.6*p.x + 1.1*p.y + 0.61*p.z);
                float ridge = sin(2.4*p.x - 1.6*p.y + 0.28*p.z + wave);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap) + float2(0.065*wave,0.044*ridge);
                // Approximate the three tube lights at z = 10, 28 and 46 in object space.
                float lightZ = p.z < 19.0 ? 10.0 : (p.z < 37.0 ? 28.0 : 46.0);
                float dz = abs(p.z-lightZ);
                half axial = rcp(1.0 + 0.055 * dz * dz);
                half upper = saturate(0.5 + p.y * 0.19);
                half oblique = saturate(0.50 + p.x*0.11 + p.y*0.08);
                half illumination = (0.245h + 0.27h*upper + axial*(0.23h + 0.43h*oblique))
                                  * (0.96h + 0.105h*ridge + 0.065h*wave);
                // A soft shadow across the closed ends, with light on the raised fold.
                half cap = smoothstep(0.60h, 0.90h, abs(input.normalOS.z));
                half fold = saturate(1.0h - abs(dot(p.xy,p.xy) * 0.32h - 1.0h));
                illumination *= lerp(1.0h, 0.57h + 0.57h * fold, cap);
                // Broad wet highlights evaluated per vertex. Fade before switching
                // light sources so head motion cannot snap the highlight.
                float3 view = normalize(TransformWorldToObject(GetCameraPositionWS()) - p);
                float3 light = normalize(float3(0.45,0.8,lightZ) - p);
                half spec = saturate(dot(reflect(-view, input.normalOS), light));
                half spec4 = spec * spec * spec * spec;
                half edge = 1.0h - saturate(abs(dot(view, input.normalOS)));
                half glint = (spec4 * spec4 * spec4 + 0.32h*edge*edge*axial)
                           * (1.0h - smoothstep(5.0, 9.0, dz));
                half depth = smoothstep(5.0, 29.0, distance(GetCameraPositionWS(), world));
                o.tone = half4(illumination * lerp(half3(0.87,0.76,1.09), half3(1.11,1.04,0.94), axial), depth);
                o.stressAndGlint = half4(input.color.rgb, glint);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 cells = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                // One adjacent height sample breaks up the wet reflection along the cell ridges.
                half beside = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv + float2(0.00586,-0.00195)).r;
                half slope = clamp((cells.r - beside) * 1.6h, -0.24h, 0.28h);
                half3 col = cells * _BaseColor.rgb * input.tone.rgb;
                col *= 1.0h + slope * 0.38h;
                col += half3(0.011h, 0.0012h, 0.0038h);
                // Preserve the relief of the cells even under the stress overlay.
                half3 stress = input.stressAndGlint.rgb;
                half heat = saturate(stress.r - stress.b);
                half3 hot = stress * (0.25h + 0.70h * cells.r) * (0.62h + 0.38h * input.tone.r);
                col = lerp(col * stress, hot, heat * 0.70h);
                // XR hover affects the entire renderer. Keep its blue highlight
                // out of the tissue pigment and only lift the lit cell surfaces.
                half sheen = smoothstep(0.42h, 0.94h, cells.r + slope) * input.tone.r;
                half selection = min(0.032h, _EmissionColor.b * 0.024h + _EmissionColor.r * 0.04h);
                col += half3(1.0h, 0.31h, 0.19h) * sheen * (0.015h + selection);
                half film = (0.20h + 0.80h*sheen) * input.stressAndGlint.a;
                col += half3(0.23h, 0.107h, 0.083h) * film * (1.0h - heat*0.75h);
                col = lerp(col, half3(0.026h,0.0017h,0.0058h), input.tone.a * 0.90h);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
