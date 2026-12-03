// Stone, wood and plaster for the Jianghu mood: physically based light with procedural grain,
// moss that settles on upward faces, and a wet sheen with puddles. Needs no textures or UVs,
// so it works on every generated mesh.
Shader "MasterShifu/Jianghu Surface"
{
    Properties
    {
        _BaseColor("Colour", Color) = (.5, .5, .5, 1)
        _BaseMap("Pattern (optional)", 2D) = "white" {}
        _Metallic("Metallic", Range(0, 1)) = 0
        _Smoothness("Smoothness", Range(0, 1)) = .25
        [HDR] _EmissionColor("Glow", Color) = (0, 0, 0, 1)
        _GrainScale("Grain scale", Float) = 1
        _GrainStretch("Grain stretch (wood runs along Y)", Vector) = (1, 1, 1, 0)
        _GrainStrength("Grain strength", Range(0, 1)) = .5
        _Bump("Bump", Range(0, 2)) = .6
        _MossColor("Moss colour", Color) = (.2, .35, .12, 1)
        _Moss("Moss amount", Range(0, 1)) = 0
        _Wet("Wetness", Range(0, 1)) = 0
        _Puddles("Puddles", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _EmissionColor;
                half4 _MossColor;
                float4 _GrainStretch;
                half _Metallic, _Smoothness, _GrainScale, _GrainStrength, _Bump, _Moss, _Wet, _Puddles;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float3 grainPos : TEXCOORD3;
                half fogFactor : TEXCOORD4;
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord : TEXCOORD5;
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float Hash(float3 p)
            {
                p = frac(p * .1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(
                    lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y),
                    f.z);
            }

            // 'footprint' is how many noise cells one screen pixel covers. Once a pixel covers most of
            // a cell the noise can only sparkle as the camera moves, so it fades to its average instead.
            float Soft(float3 p, float footprint)
            {
                float keep = saturate(1.4 - footprint * 2.4);
                return keep > 0 ? lerp(.5, Noise(p), keep) : .5;
            }

            float Fbm(float3 p, float footprint)
            {
                return Soft(p, footprint) * .5 + Soft(p * 2.03 + 17.1, footprint * 2.03) * .3 + Soft(p * 4.1 + 43.7, footprint * 4.1) * .2;
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                // Grain follows the object, in metres, so a prop that moves keeps its pattern.
                float3 scale = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
                float3 origin = UNITY_MATRIX_M._m03_m13_m23;
                output.grainPos = input.positionOS.xyz * scale + frac(origin * .137) * 23.0;
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                output.shadowCoord = GetShadowCoord(position);
            #endif
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 flatNormal = normalize(input.normalWS);
                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float distance = length(GetCameraPositionWS() - input.positionWS);
                // Fine detail fades out far away, where it would only shimmer.
                float detail = saturate(1 - distance / 90.0);

                float3 p = input.grainPos * _GrainScale * _GrainStretch.xyz;
                float3 grain = p * 2.2;
                float footprint = max(length(ddx(grain)), length(ddy(grain)));
                float ground = max(length(ddx(input.grainPos)), length(ddy(input.grainPos)));
                float fine = Fbm(grain, footprint);
                float broad = Soft(input.grainPos * .21 + 5.3, ground * .21) * .65 + Soft(input.grainPos * .57 + 9.1, ground * .57) * .35;
                float up = flatNormal.y;

                half4 pattern = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = _BaseColor.rgb * pattern.rgb;
                albedo *= lerp(1, lerp(.62, 1.22, fine), _GrainStrength * detail);
                albedo *= lerp(1, lerp(.70, 1.12, broad), _GrainStrength);
                half smoothness = _Smoothness * lerp(1, lerp(.6, 1.2, fine), detail);

                // Moss gathers on upward faces first, then creeps down the sides in patches.
                float mossNoise = Soft(input.grainPos * .45 + 11.7, ground * .45) * .7 + fine * .3;
                float cover = _Moss * (.30 + .70 * saturate(up * 1.4 + .15));
                float moss = smoothstep(.42, .62, cover + (mossNoise - .5) * .85) * step(.001, _Moss);
                half3 mossColour = _MossColor.rgb * lerp(.55, 1.35, Soft(p * 5.1 + 3.0, footprint * 2.32));
                albedo = lerp(albedo, mossColour, moss);
                smoothness = lerp(smoothness, .06, moss);

                // Rain: everything darkens and shines a little, and flat ground holds puddles.
                float flatGround = saturate(up * 6 - 5);
                float puddle = _Puddles * flatGround * smoothstep(.50, .66, Soft(input.grainPos * .16 + 2.1, ground * .16) * .7 + broad * .3) * (1 - moss);
                float wet = saturate(_Wet * (1 - moss * .6) + puddle);
                albedo *= lerp(1, .58, wet);
                smoothness = lerp(smoothness, lerp(.70, .93, puddle), wet);

                // Bump: sample the grain a little to each side along the surface and tilt the normal
                // down the slope. Done in the object's own space, so it needs no tangents or UVs.
                float3 normalWS = flatNormal;
                float bump = _Bump * detail * (1 - puddle) * (1 + moss * .6);
                if (bump > .001)
                {
                    float3x3 turn = (float3x3)UNITY_MATRIX_M;
                    float3 n = normalize(mul(flatNormal, turn));
                    float3 side = normalize(cross(n, abs(n.y) < .95 ? float3(0, 1, 0) : float3(1, 0, 0)));
                    float3 along = cross(n, side);
                    const float step = .025;
                    float3 scale = _GrainScale * _GrainStretch.xyz * 2.2;
                    float h1 = Fbm((input.grainPos + side * step) * scale, footprint);
                    float h2 = Fbm((input.grainPos + along * step) * scale, footprint);
                    float3 slope = normalize(mul(turn, side)) * (h1 - fine) + normalize(mul(turn, along)) * (h2 - fine);
                    normalWS = normalize(flatNormal - slope * (bump * .012 / step));
                }

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.metallic = _Metallic * (1 - moss);
                surface.smoothness = saturate(smoothness);
                surface.occlusion = lerp(1, lerp(.72, 1, fine), _GrainStrength * detail);
                surface.emission = _EmissionColor.rgb;
                surface.alpha = 1;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewDir;
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                inputData.shadowCoord = input.shadowCoord;
            #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
            #else
                inputData.shadowCoord = float4(0, 0, 0, 0);
            #endif
                inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1), input.fogFactor);
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 colour = UniversalFragmentPBR(inputData, surface);
                colour.rgb = MixFog(colour.rgb, inputData.fogCoord);
                return half4(colour.rgb, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Universal Render Pipeline/Lit"
}
