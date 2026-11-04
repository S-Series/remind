Shader "ReMind/Demo/Comet Star"
{
    Properties
    {
        [HDR] _Color("HDR Tint", Color) = (1,1,1,1)
        _StarStrength("Star Rays", Range(0,1)) = 1
        _Sharpness("Glow Sharpness", Range(1,20)) = 9
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend One One, Zero One
        ZWrite Off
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
                float _StarStrength;
                float _Sharpness;
            CBUFFER_END
            struct Input { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Output { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            Output Vert(Input input)
            {
                Output output;
                float3 center=TransformWorldToView(TransformObjectToWorld(float3(0,0,0)));
                float2 scale=float2(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m01_m11_m21));
                center.xy+=input.positionOS.xy*scale;
                output.positionCS=mul(UNITY_MATRIX_P,float4(center,1));
                output.uv=input.uv;
                return output;
            }
            half4 Frag(Output input):SV_Target
            {
                float2 p=input.uv*2-1;
                float glow=exp(-dot(p,p)*_Sharpness);
                float rays=pow(saturate(1-abs(p.x)*18),2)*exp(-abs(p.y)*3.5)
                    +pow(saturate(1-abs(p.y)*18),2)*exp(-abs(p.x)*3.5);
                float edge=1-smoothstep(.65,1,max(abs(p.x),abs(p.y)));
                float mask=(glow+rays*_StarStrength)*edge;
                return half4(_Color.rgb*_Color.a*mask,0);
            }
            ENDHLSL
        }
    }
}
