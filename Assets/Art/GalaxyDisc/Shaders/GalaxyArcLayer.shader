Shader "ReMind/Galaxy Arc/Layer"
{
    Properties
    {
        _BaseMap("Source Image", 2D) = "black" {}
        [HDR] _Tint("Tint", Color) = (1,1,1,1)
        _Intensity("Emission", Range(0,4)) = 1
        _Opacity("Opacity", Range(0,1)) = 1
        _RotationSpeed("Rotation Degrees Per Second", Float) = 0
        _FlowSpeed("Light Flow Cycles Per Second", Float) = 0.05
        _FlowStrength("Light Flow Strength", Range(0,0.3)) = 0.08
        _Phase("Flow Phase", Range(0,1)) = 0
        _BlackPoint("Black Background Cutoff", Range(0,0.05)) = 0.0005
        _BlackSoftness("Black Background Softness", Range(0.001,0.08)) = 0.002
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend One One, Zero One
        ZWrite Off
        ZTest LEqual
        Cull Off
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _Tint;
                float _Intensity, _Opacity, _RotationSpeed, _FlowSpeed, _FlowStrength;
                float _Phase, _BlackPoint, _BlackSoftness;
            CBUFFER_END
            struct Input { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Output { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            Output Vert(Input input)
            {
                Output output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }
            half4 Frag(Output input):SV_Target
            {
                float angle = radians(_RotationSpeed) * _Time.y;
                float sine, cosine; sincos(angle, sine, cosine);
                float2 centered = input.uv - 0.5;
                float2 uv = float2(cosine * centered.x - sine * centered.y,
                    sine * centered.x + cosine * centered.y) + 0.5;
                half4 image = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
                float inside = step(0, uv.x) * step(uv.x, 1) * step(0, uv.y) * step(uv.y, 1);
                // RGB source images have no alpha. Remove only their black matte at sampling time.
                float peak = max(image.r, max(image.g, image.b));
                float coverage = smoothstep(_BlackPoint, _BlackPoint + max(_BlackSoftness, 0.0001), peak);
                float polar = atan2(centered.y, centered.x);
                float flow = 1 + _FlowStrength * sin(polar * 3 - (_Time.y * _FlowSpeed + _Phase) * 6.2831853);
                float alpha = image.a * _Tint.a * _Opacity * coverage * inside;
                // Additive blending ignores returned alpha, so coverage attenuates emitted RGB explicitly.
                return half4(image.rgb * _Tint.rgb * _Intensity * flow * alpha, 0);
            }
            ENDHLSL
        }
    }
}
