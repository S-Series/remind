Shader "ReMind/Demo/Comet Trail"
{
    Properties
    {
        [HDR] _Color("HDR Tint", Color) = (1,1,1,1)
        _LengthFade("Length Fade", Range(0,1)) = 1
        _NoiseStrength("Flow Noise", Range(0,0.3)) = 0.12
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
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _LengthFade;
                float _NoiseStrength;
            CBUFFER_END
            struct Input { float4 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Output { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Output Vert(Input input)
            {
                Output output;
                output.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                output.uv=input.uv;
                output.color=input.color;
                return output;
            }
            half4 Frag(Output input):SV_Target
            {
                float width=pow(saturate(1-abs(input.uv.y*2-1)),1.5);
                float lengthFade=lerp(1,pow(saturate(1-input.uv.x),.7),_LengthFade);
                float flow=.5+.5*sin(input.uv.x*38-_Time.y*2.1)*sin(input.uv.x*87+input.uv.y*11-_Time.y*1.3);
                float noise=lerp(1-_NoiseStrength,1,flow);
                // One/One blending ignores returned alpha: attenuate the emitted RGB explicitly.
                half alpha=input.color.a*_Color.a*width*lengthFade*noise;
                return half4(input.color.rgb*_Color.rgb*alpha,0);
            }
            ENDHLSL
        }
    }
}
