Shader "ReMind/JacketMotion/Head"
{
    Properties
    {
        _BaseMap("Density", 2D) = "white" {}
        [HDR] _Color("HDR Tint", Color) = (1,1,1,1)
        _Intensity("Intensity", Range(0,8)) = 1
        _StarStrength("Small Star Rays", Range(0,1)) = 0.2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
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
                half4 _Color;
                float _Intensity;
                float _StarStrength;
            CBUFFER_END
            struct Input { float4 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Output { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Output Vert(Input input)
            {
                Output output;
                float3 center=TransformWorldToView(TransformObjectToWorld(float3(0,0,0)));
                float2 scale=float2(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m01_m11_m21));
                center.xy+=input.positionOS.xy*scale;
                output.positionCS=mul(UNITY_MATRIX_P,float4(center,1));
                output.uv=input.uv;
                output.color=input.color;
                return output;
            }
            half4 Frag(Output input):SV_Target
            {
                float2 p=input.uv*2-1;
                float glow=exp(-dot(p,p)*10);
                float rays=pow(saturate(1-abs(p.x)*18),2)*exp(-abs(p.y)*3.5)
                    +pow(saturate(1-abs(p.y)*18),2)*exp(-abs(p.x)*3.5);
                float mask=(glow+rays*_StarStrength)*(1-smoothstep(.65,1,max(abs(p.x),abs(p.y))));
                half4 density=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,TRANSFORM_TEX(input.uv,_BaseMap));
                return half4(density.rgb*input.color.rgb*_Color.rgb*_Intensity*density.a*input.color.a*_Color.a*mask,0);
            }
            ENDHLSL
        }
    }
}
