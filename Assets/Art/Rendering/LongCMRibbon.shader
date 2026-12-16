Shader "REmind/Notes/Long CM Ribbon"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Ribbon", 2D) = "white" {}
        _TopColor("Top Color", Color) = (0.39215687, 0.4352941, 0.69803923, 1)
        _SideColor("Side Color", Color) = (0.28, 0.32, 0.52, 1)
        [HDR] _EdgeColor("Edge Color", Color) = (1, 1, 1, 1)
        _EdgeIntensity("Edge Intensity", Range(0, 10)) = 5
        _BorderWidth("Border Width (World Units)", Range(0.001, 0.2)) = 0.1
        _GlowWidth("Inner Glow Width (World Units)", Range(0.001, 0.5)) = 0.5
        _RibbonWidth("Ribbon Width", Float) = 6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NoteVisibility.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _SideColor;
                half4 _EdgeColor;
                float _EdgeIntensity;
                float _BorderWidth;
                float _GlowWidth;
                float _RibbonWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 face : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float worldWidth : TEXCOORD1;
                float face : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.uv = input.uv;
                output.face = input.face.x;
                output.worldWidth = length(unity_ObjectToWorld._m00_m10_m20) * _RibbonWidth;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half visibility = NoteVisibility(input.positionWS);
                if (input.face > 0.5)
                    return half4(_SideColor.rgb, _SideColor.a * visibility);

                float edgeDistance = min(input.uv.x, 1.0 - input.uv.x) * input.worldWidth;
                float antialias = max(fwidth(edgeDistance), 0.00001);
                float border = 1.0 - smoothstep(_BorderWidth - antialias,
                    _BorderWidth + antialias, edgeDistance);
                float glow = 1.0 - smoothstep(_BorderWidth,
                    _BorderWidth + _GlowWidth, edgeDistance);
                half4 fill = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * _TopColor;
                half3 color = fill.rgb + _EdgeColor.rgb * glow * glow * 0.35;
                color = lerp(color, _EdgeColor.rgb * _EdgeIntensity, border);
                return half4(color, lerp(fill.a, 1.0, border) * visibility);
            }
            ENDHLSL
        }
    }

    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
