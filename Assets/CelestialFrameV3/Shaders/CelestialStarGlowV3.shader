Shader "Celestial Frame V3/Star Glow"
{
    Properties
    {
        _MainTex ("Star Glow", 2D) = "white" {}
        _Color ("Glow Color", Color) = (1, 0.98, 0.92, 0.85)
        _Intensity ("Glow Intensity", Range(0, 2)) = 1.7
        _HaloStrength ("Soft Halo Strength", Range(0, 1)) = 0.4
        _HaloSpread ("Soft Halo Spread", Range(1, 2)) = 1.7
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One, Zero One
        ZWrite Off
        ZTest LEqual
        Cull Off
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Output { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            sampler2D _MainTex;
            float4 _MainTex_ST;
            half4 _Color;
            float _Intensity,_HaloStrength,_HaloSpread;
            Output vert(Input v)
            {
                Output o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=TRANSFORM_TEX(v.uv,_MainTex);
                return o;
            }
            half4 frag(Output i) : SV_Target
            {
                half4 core=tex2D(_MainTex,i.uv);
                float2 centered=i.uv-.5;
                half halo=tex2D(_MainTex,centered/max(_HaloSpread,1)+.5).a;
                // Widen inside the existing quad and fade before its edges become visible.
                half edgeFade=1-smoothstep(.35,.5,max(abs(centered.x),abs(centered.y)));
                half coverage=saturate(core.a+halo*_HaloStrength*edgeFade);
                half luminance=dot(core.rgb,half3(.2126,.7152,.0722));
                half3 color=lerp(core.rgb,luminance.xxx,.65)*_Color.rgb*_Intensity;
                return half4(color,coverage*_Color.a);
            }
            ENDCG
        }
    }
}

