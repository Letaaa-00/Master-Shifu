// Soft round puffs for the Jianghu mood's drifting mist and floating dust. Used by particle
// systems: the particle colour sets tint and opacity. "Glow" 1 adds light instead of covering.
Shader "MasterShifu/Jianghu Mist"
{
    Properties
    {
        [HDR] _Color("Tint", Color) = (1, 1, 1, 1)
        _Glow("Glow (0 mist, 1 dust in light)", Range(0, 1)) = 0
        _SoftDistance("Soft edge distance", Float) = 3
        _NearFade("Fade near lens", Float) = 6
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Mist"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Glow, _SoftDistance, _NearFade;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float4 screenPos : TEXCOORD1; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color * _Color;
                output.uv = input.uv;
                output.screenPos = ComputeScreenPos(output.positionCS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 centred = input.uv * 2 - 1;
                float puff = saturate(1 - dot(centred, centred));
                puff = puff * puff * (3 - 2 * puff);

                float2 screenUV = input.screenPos.xy / input.screenPos.w;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float depth = input.screenPos.w;
                float soft = saturate((sceneDepth - depth) / max(.01, _SoftDistance));
                float near = saturate((depth - .6) / max(.01, _NearFade));

                half alpha = input.color.a * puff * soft * near;
                return half4(input.color.rgb * alpha, alpha * (1 - _Glow));
            }
            ENDHLSL
        }
    }
}
