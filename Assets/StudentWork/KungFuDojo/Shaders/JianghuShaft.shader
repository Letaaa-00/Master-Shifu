// A soft beam of light for the Jianghu mood. Drawn on an open cylinder: bright through the middle,
// fading at the silhouette, at both ends, near the lens and where it meets solid things.
Shader "MasterShifu/Jianghu Light Shaft"
{
    Properties
    {
        [HDR] _Color("Colour", Color) = (.8, .95, 1, 1)
        _Strength("Strength", Range(0, 2)) = .35
        _Seed("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Shaft"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Strength, _Seed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 screenPos : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            // Repeats every 'wrap' cells across, so the pattern joins up around the tube.
            float Noise(float2 p, float wrap)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                float x0 = fmod(i.x, wrap), x1 = fmod(i.x + 1, wrap);
                return lerp(lerp(Hash(float2(x0, i.y)), Hash(float2(x1, i.y)), f.x), lerp(Hash(float2(x0, i.y + 1)), Hash(float2(x1, i.y + 1)), f.x), f.y);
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
                output.uv = input.uv;
                output.screenPos = ComputeScreenPos(position.positionCS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float facing = abs(dot(normalize(input.normalWS), viewDir));
                float core = facing * facing * facing;

                // uv.y runs from the ground (0) to the top of the beam (1).
                float along = smoothstep(0, .10, input.uv.y) * smoothstep(1, .30, input.uv.y);
                // Slow streaks of dust drifting down the beam.
                float streak = Noise(float2(input.uv.x * 26, input.uv.y * 2.2 + _Time.y * .035 + _Seed), 26);
                streak = lerp(.45, 1.25, streak) * lerp(.8, 1.1, Noise(float2(input.uv.x * 7, _Time.y * .05 + _Seed * 3), 7));

                float2 screenUV = input.screenPos.xy / input.screenPos.w;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float depth = input.screenPos.w;
                float soft = saturate((sceneDepth - depth) / 3.0);
                float near = saturate((depth - 2.0) / 10.0);
                float far = saturate(1 - depth / 320.0);

                half3 colour = _Color.rgb * (_Strength * core * along * streak * soft * near * far);
                return half4(colour, 0);
            }
            ENDHLSL
        }
    }
}
