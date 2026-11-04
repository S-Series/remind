Shader "ReMind/JacketMotion/Trail"
{
    Properties
    {
        _BaseMap("Density", 2D) = "white" {}
        [HDR] _Color("HDR Tint", Color) = (1,1,1,1)
        _Intensity("Intensity", Range(0,8)) = 1
        _FlipU("Flip U", Range(0,1)) = 0
        _LengthFade("Length Fade", Range(0,1)) = 1
        _NoiseStrength("Flow Noise", Range(0,0.3)) = 0.08
        _WidthPower("Width Falloff Power", Range(0.25,4)) = 1.5
        _EdgeSoftness("Edge Softness", Range(0.05,1)) = 1
        _LengthPower("Length Falloff Power", Range(0.1,4)) = 0.7
        _WidthVariation("Soft Width Variation", Range(0,0.35)) = 0
        _SwayStrength("Center Sway", Range(0,0.2)) = 0
        _MotionTime("Motion Time", Float) = 0
        _LoopDuration("Loop Duration", Float) = 2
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
                float _FlipU;
                float _LengthFade;
                float _NoiseStrength;
                float _WidthPower;
                float _EdgeSoftness;
                float _LengthPower;
                float _WidthVariation;
                float _SwayStrength;
                float _MotionTime;
                float _LoopDuration;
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
                float u=lerp(input.uv.x,1-input.uv.x,step(.5,_FlipU));
                float phase=frac(_MotionTime/max(_LoopDuration,.0001))*6.28318530718;
                float center=input.uv.y*2-1;
                // End anchoring keeps the optical center attached to the head and inside the ribbon.
                float anchor=sin(saturate(u)*3.14159265359);
                float sway=_SwayStrength*anchor*sin(u*11+phase)*sin(u*23-phase*2);
                float variation=1-_WidthVariation*anchor*(.5+.5*sin(u*17+phase)*sin(u*7-phase*2));
                float width=pow(saturate((1-abs((center-sway)/max(variation,.5)))/max(_EdgeSoftness,.01)),max(_WidthPower,.01));
                if (_SwayStrength+_WidthVariation > .0001)
                    width*=1-smoothstep(.85,1,abs(center));
                float along=lerp(1,pow(saturate(1-u),max(_LengthPower,.01)),_LengthFade);
                float flow=.5+.5*sin(u*38-phase)*sin(u*87+input.uv.y*11-phase*2);
                half4 density=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,TRANSFORM_TEX(input.uv,_BaseMap));
                // One/One blending requires alpha, width and length masks in the emitted RGB.
                float alpha=density.a*input.color.a*_Color.a*width*along*lerp(1-_NoiseStrength,1,flow);
                return half4(density.rgb*input.color.rgb*_Color.rgb*_Intensity*alpha,0);
            }
            ENDHLSL
        }
    }
}
