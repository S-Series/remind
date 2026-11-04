Shader "Celestial Frame V3/Studio Metal"
{
    Properties
    {
        _BaseColor ("Metal Color", Color)=(0.95,0.865,0.71,1)
        _Metallic ("Metallic", Range(0,1))=0.96
        _Smoothness ("Smoothness", Range(0,1))=0.86
        _SurfaceMap ("Metallic (R) Smoothness (A)",2D)="white" {}
        _BumpMap ("Brushed Normal",2D)="bump" {}
        _BumpScale ("Normal Strength",Range(0,1))=0.23
        _Environment ("Studio Reflection",Cube)="" {}
        _ReflectionStrength ("Reflection Strength",Range(0,3))=1
        _HighlightColor ("Studio Highlight Color",Color)=(1,0.97,0.9,1)
        _HighlightStrength ("Studio Highlight Strength",Range(0,4))=2.8
        [HDR] _EmissionColor ("Subtle Emission",Color)=(0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex:POSITION; float3 normal:NORMAL; float4 tangent:TANGENT; float2 uv:TEXCOORD0; };
            struct Output { float4 vertex:SV_POSITION;float3 pos:TEXCOORD0;float3 normal:TEXCOORD1;
                float3 tangent:TEXCOORD2;float3 bitangent:TEXCOORD3;float2 uv:TEXCOORD4; };
            sampler2D _SurfaceMap,_BumpMap;
            samplerCUBE _Environment;
            float4 _BaseColor,_EmissionColor,_HighlightColor;
            float _Metallic,_Smoothness,_BumpScale,_ReflectionStrength,_HighlightStrength;
            Output vert(Input v)
            {
                Output o;o.vertex=UnityObjectToClipPos(v.vertex);
                o.pos=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.tangent=UnityObjectToWorldDir(v.tangent.xyz);
                o.bitangent=cross(o.normal,o.tangent)*v.tangent.w*unity_WorldTransformParams.w;
                o.uv=v.uv;return o;
            }
            float3 fresnel(float cosine,float3 f0){return f0+(1-f0)*pow(1-saturate(cosine),5);}
            float3 lightBRDF(float3 n,float3 v,float3 l,float3 radiance,float3 baseColor,float metal,float rough,float3 f0)
            {
                float3 h=normalize(v+l);
                float nv=max(.001,dot(n,v)),nl=saturate(dot(n,l)),nh=saturate(dot(n,h)),vh=saturate(dot(v,h));
                float a=rough*rough,a2=a*a,denom=nh*nh*(a2-1)+1;
                float d=a2/max(.00001,UNITY_PI*denom*denom);
                float k=(rough+1)*(rough+1)/8;
                float g=(nv/(nv*(1-k)+k))*(nl/(nl*(1-k)+k));
                float3 f=fresnel(vh,f0);
                float3 spec=d*g*f/max(.001,4*nv*nl);
                return ((1-f)*(1-metal)*baseColor/UNITY_PI+spec)*radiance*nl;
            }
            float4 frag(Output i):SV_Target
            {
                float4 surface=tex2D(_SurfaceMap,i.uv);
                float metal=saturate(_Metallic*surface.r);
                float smooth=saturate(_Smoothness*surface.a),rough=max(.09,1-smooth);
                float3 normalTS=UnpackNormal(tex2D(_BumpMap,i.uv));
                float3 n=normalize(i.normal+i.tangent*normalTS.x*_BumpScale+i.bitangent*normalTS.y*_BumpScale);
                float3 v=normalize(_WorldSpaceCameraPos-i.pos);
                float3 f0=lerp(float3(.04,.04,.04),_BaseColor.rgb,metal);
                // A nearby virtual studio gives broad planar bands varied reflections.
                float3 center=mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz;
                float3 studioRay=normalize(reflect(-v,n)+(i.pos-center)*.18);
                float3 reflected=texCUBElod(_Environment,float4(studioRay,rough*6)).rgb;
                float3 f=fresnel(saturate(dot(n,v)),f0);
                float3 color=reflected*f*_ReflectionStrength*(1-.28*rough);
                color+=lightBRDF(n,v,normalize(float3(-.45,.65,-.70)),float3(1.1,1.08,1.02),_BaseColor.rgb,metal,rough,f0);
                color+=lightBRDF(n,v,normalize(float3(.65,-.25,-.66)),float3(.48,.49,.52),_BaseColor.rgb,metal,rough,f0);
                // Localized studio strips break up flat ring faces without lighting every surface equally.
                float2 plane=mul((float3x3)UNITY_MATRIX_V,i.pos-center).xy;
                float2 radial=plane*rsqrt(max(dot(plane,plane),.000001));
                float key=saturate(dot(radial,float2(-.6,.8)));
                float fill=saturate(dot(radial,float2(.8,.6)));
                float lower=saturate(dot(radial,float2(-.6,-.8)));
                float strips=.15*pow(key,8)+.85*pow(key,64)+.65*pow(fill,96)+.8*pow(lower,64);
                color+=_HighlightColor.rgb*strips*_HighlightStrength*metal*smooth*saturate(dot(n,v));
                color+=_BaseColor.rgb*(1-metal)*.15+_EmissionColor.rgb;
                return float4(color,1);
            }
            ENDCG
        }
    }
}
