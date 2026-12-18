Shader "Depot/Midnight mist"
{
    Properties { _Grain("Turbulence", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Steam"
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Vertex
            {
                float3 pos : POSITION;
                float4 corners : TEXCOORD0;
                float2 effect : TEXCOORD1;
                half4 color : COLOR;
            };
            struct Pixel
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 fx : TEXCOORD1;
                float3 color : TEXCOORD2;
            };
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            CBUFFER_START(UnityPerMaterial)
                float4 _Lantern;
                float _Seconds, _InMenu;
            CBUFFER_END

            Pixel Vert(Vertex v)
            {
                Pixel o;
                float3 p=TransformObjectToWorld(v.pos);
                float type=v.effect.x;
                float seed=v.effect.y;
                float age=frac(seed+_Seconds*.218);
                float2 corner=v.corners.xy*v.corners.zw*.5;
                float opacity=1;
                if(type==1)
                {
                    p+=float3(-age*(2+sin(seed*35)*.48),age*2.39,age*1.52);
                    corner*=.72+age*2.42;
                    opacity=sin(age*3.14159)*.52;
                }
                else if(type==2)
                {
                    age=frac(seed+_Seconds*.143);
                    p+=float3(sign(p.x)*age*.55,.436*age+sin(seed*67)*.1,-age*3.25);
                    corner*=.49+1.47*age;
                    opacity=sin(age*3.14159)*.19;
                }
                else if(type==3)
                {
                    p+=float3(sin(seed*621+_Seconds*.71)*.4,cos(seed*102+_Seconds*.923)*.32,
                        .6*sin(seed*96+_Seconds*.52));
                    opacity=.34+.32*sin(_Seconds*1.72+69*seed);
                }
                else if(type==4)
                {
                    p.y=frac((p.y-_Seconds*(5.72+seed*2))*.125)*8-.49;
                    corner.x-=corner.y*.13;
                    opacity=.19;
                }
                else if(type==6) p=_Lantern.xyz;
                float3 view=TransformWorldToView(p);
                opacity*=smoothstep(.31,1.56,-view.z);
                view.xy+=corner;
                o.pos=mul(UNITY_MATRIX_P,float4(view,1));
                o.uv=v.corners.xy;
                o.fx=float4(type,seed,age,opacity);
                o.color=SRGBToLinear(v.color.rgb);
                return o;
            }

            half4 Frag(Pixel f) : SV_Target
            {
                float r2=dot(f.uv,f.uv);
                float r=sqrt(r2);
                float type=f.fx.x;
                float alpha=0;
                float energy=0;
                float2 screen=GetNormalizedScreenSpaceUV(f.pos);
                float fade=lerp(1, .002+.073*smoothstep(.125,.482,screen.x),_InMenu);
                if(type==1 || type==2)
                {
                    float2 uv=f.uv*.213 + float2(f.fx.y*8.15,f.fx.z*.066);
                    float noise=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv).r;
                    noise+=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*2.39+_Seconds*.018).r*.52;
                    alpha=smoothstep(.26,1.23,1.12*noise+.34-r)*f.fx.w;
                    energy=alpha*(type==1 ? .89 : .58);
                }
                else if(type==3 || type==4) energy=saturate(1-r2)*f.fx.w;
                else if(type==5) energy=exp2(-r*4.82)*saturate(1-r)*.49*f.fx.w;
                else energy=(.047/(.024+r2))*saturate(1-r)*f.fx.w;
                return half4(f.color*energy*fade,alpha);
            }
            ENDHLSL
        }
    }
}
