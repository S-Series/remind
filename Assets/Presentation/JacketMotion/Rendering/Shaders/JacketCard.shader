Shader "ReMind/JacketMotion/Card"
{
    Properties
    {
        _BaseMap("Jacket", 2D) = "white" {}
        _Color("Tint", Color) = (1,1,1,1)
        _Intensity("Intensity", Range(0,2)) = 1
        _UVRect("Sprite UV Rect", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        ZWrite On
        ZTest LEqual
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _UVRect;
                half4 _Color;
                float _Intensity;
            CBUFFER_END
            struct Input { float4 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Output { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Output Vert(Input input)
            {
                Output output;
                output.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                output.uv=lerp(_UVRect.xy,_UVRect.zw,TRANSFORM_TEX(input.uv,_BaseMap));
                output.color=input.color;
                return output;
            }
            half4 Frag(Output input):SV_Target
            {
                // Sprite UVs are supplied by the binder; the separate square backing writes opaque depth.
                half3 color=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv).rgb*input.color.rgb*_Color.rgb*_Intensity;
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
