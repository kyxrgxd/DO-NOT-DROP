Shader "Depot/Midnight enamel"
{
    Properties
    {
        _Grain("Rain marks", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Station at night"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct Vertex
            {
                float3 pos : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float2 finish : TEXCOORD0;
            };
            struct Pixel
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 color : TEXCOORD2;
                float2 finish : TEXCOORD3;
            };
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            CBUFFER_START(UnityPerMaterial)
                float4 _Lantern, _LanternAxis, _Porter, _Trunk, _Sodium;
                float _Seconds, _InMenu, _FogDensity;
            CBUFFER_END

            Pixel Vert(Vertex v)
            {
                Pixel o;
                o.world = TransformObjectToWorld(v.pos);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.color = SRGBToLinear(v.color.rgb);
                o.finish = v.finish;
                return o;
            }

            float3 Grit(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv).rgb;
            }

            static const float3 mist = float3(.142,.286,.319);
            static const float3 arc = float3(.376,.791,1);
            static const float3 headlight = float3(0,3.256,-1.15);

            float3 CloudDeck(float3 ray)
            {
                float2 uv = ray.xy/(.72+ray.y*.46);
                float2 wind = _Seconds*float2(.004,.00036);
                float cloud = Grit(uv*float2(.59,1.93)-wind).r;
                cloud += Grit(uv*float2(1.38,4.2)-wind*1.1).r*.52;
                cloud += Grit(uv*float2(3.9,10.2)-wind*1.3).r*.19;
                float3 sky = lerp(mist, float3(.009,.029,.069),smoothstep(.0,.54,ray.y));
                float glow = distance(ray, normalize(float3(-.278,.309,1)));
                float halo = .029/(.013+glow*glow*8.6);
                sky += arc*halo*.49;
                sky += float3(1,.94,.71)*(1-smoothstep(.047,.0484,glow))*.94;
                sky *= 1.17-.78*smoothstep(.52,1.23,cloud);
                sky += arc*.055*cloud*(1-smoothstep(.03,.41,ray.y));
                return sky;
            }

            // Integrate a soft shaft along the closest visible part of the viewing ray.
            float Shaft(float3 ray,float distanceToEye,float3 origin,float3 axis,float width,float spread)
            {
                float3 delta = _WorldSpaceCameraPos-origin;
                float c=dot(ray,axis);
                float t = clamp((dot(delta,axis)*c-dot(delta,ray))/max(.001,1-c*c),0,distanceToEye);
                float3 p = delta+ray*t;
                float z = dot(p,axis);
                float r = width+max(z,0)*spread;
                float3 d = p-axis*z;
                return saturate(1+z*9)*exp2(-2.44*dot(d,d)/(r*r))/(1+abs(z)*.69);
            }

            float3 Lamp(float3 pointToLight, float3 n, float3 eye,float3 base,float gloss,float power)
            {
                float d2 = max(.001,dot(pointToLight,pointToLight));
                float3 l = pointToLight*rsqrt(d2);
                float facing = saturate(dot(n,l));
                float h = saturate(dot(n,SafeNormalize(eye+l)));
                float spec = pow(h,gloss)*smoothstep(0,.15,facing);
                return (base*(facing+.026)+spec*.32)*power/(.39+d2);
            }

            float Shade(float2 d,float width,float depth)
            {
                d/=float2(width,depth);
                return 1-.93*exp2(-1.6*dot(d,d));
            }

            // Varied rain-slick slabs. Perturbing reflection angles stretches each
            // lamp towards the viewer while leaving dark, broken patches of stone.
            float3 WetStone(float3 p,float3 eye,inout float3 base,inout float3 normal)
            {
                float2 tile = p.xz*float2(1.57,1.24);
                tile.y += frac(floor(tile.x)*.5)*.8;
                float2 gap = abs(frac(tile+.5)-.5);
                float seam = saturate(min(gap.x,gap.y)*99);
                float3 drip=Grit(p.xz*float2(.92,2.4));
                float puddle = smoothstep(.34,.66,Grit(p.xz*.19).r+.096*drip.r);
                base *= (.44+.56*seam)*(.61+drip.g*.27);
                normal = normalize(normal+float3(drip.r-.5,0,drip.g-.5)*lerp(.37,.042,puddle));
                float3 r=reflect(-eye,normal);
                float3 oldLamp=normalize(float3(3.04,3,-1.16)-p);
                float3 glint = _Sodium.rgb*pow(saturate(dot(r,oldLamp)),17);
                glint += float3(1,.086,.011)*pow(saturate(dot(r,normalize(float3(1.33,1,-.93)-p))),8);
                glint += arc*pow(saturate(dot(r,normalize(_Lantern.xyz-p))),29);
                float occlusion=Shade(p.xz-_Porter.xz,.52,.38)
                    *Shade(p.xz-_Trunk.xz,.56,.31)*Shade(p.xz-float2(2.48,-.28),.53,.28);
                base*=occlusion;
                return (glint*.51+mist*.33)*(puddle+.12)*seam*occlusion;
            }

            float3 Surface(Pixel f,float3 eye,float dist)
            {
                float3 p=f.world;
                float3 n=normalize(f.normal);
                float3 face=abs(n);
                float2 uv = face.y>.7 ? p.xz : float2(face.x>face.z ? p.z:p.x,p.y);
                float3 chips=Grit(uv*.74);
                float rains=Grit(uv*float2(.86,.064)).r;
                float3 base=f.color*(.68+chips.r*.57+.124*chips.g)*(.71+.49*rains);
                bool metal=abs(f.finish.x-1)<.1;
                bool wet=abs(f.finish.x-2)<.1 && n.y>.8;
                float3 puddles=0;
                if(wet) puddles=WetStone(p,eye,base,n);
                if(f.finish.x>2.9)
                {
                    n=normalize(n+(chips-.5)*.92);
                    base*=.43+.75*chips.b;
                }
                float rim = pow(1-saturate(dot(eye,n)),3);
                float gloss=metal ? 68 : wet ? 35 : 25;
                float3 response=base*(float3(.118,.17,.22)*(.74+.26*n.y));
                float3 key=normalize(float3(.33,.56,-.92));
                float3 back=normalize(float3(-.27,.44,.89));
                response+=base*(float3(.47,.32,.205)*saturate(dot(n,key))+
                    arc*.81*saturate(dot(n,back)));
                float shine=pow(saturate(dot(n,SafeNormalize(key+eye))),gloss);
                response+=float3(.83,.78,.62)*shine*(metal ? .26:.039);
                response+=arc*(rim*.154+.24*pow(saturate(dot(n,SafeNormalize(back+eye))),gloss))*
                    saturate(dot(n,back)*2+.14);
                response+=_Sodium.rgb*Lamp(headlight-p,n,eye,base,gloss,1.89);
                response+=_Sodium.rgb*Lamp(float3(3.18,3.1,-2.31)-p,n,eye,base,gloss,2.24);
                response+=float3(.32,.91,1)*Lamp(_Lantern.xyz-p,n,eye,base,gloss,.28);
                float3 marker=float3(1.331-abs(p.x),.992-p.y,-.998-p.z);
                marker.x*=sign(p.x);
                response+=float3(1,.048,.009)*Lamp(marker,n,eye,base,gloss,.64);
                response+=puddles;
                response*=.58+.42*smoothstep(-.49,.42,p.y);
                float haze = exp2(-max(0,dist-6.3)*.035*_FogDensity);
                float lowMist = (1-smoothstep(.08,1.38,p.y))*smoothstep(4,11,dist);
                float3 fogColor = mist*(.49+.44*smoothstep(7,29,dist));
                response=lerp(fogColor,response,haze*(1-.38*lowMist));
                response+=f.color*f.finish.y*sqrt(haze);
                return response;
            }

            half4 Frag(Pixel f) : SV_Target
            {
                float3 ray = f.world-_WorldSpaceCameraPos;
                float d=max(length(ray),.001);
                ray/=d;
                float3 c = f.finish.x>8.5 ? CloudDeck(ray) : Surface(f,-ray,d);
                float lamp=Shaft(ray,d,headlight,normalize(float3(0,-.183,-1)),.27,.221);
                float beam=Shaft(ray,d,_Lantern.xyz,_LanternAxis.xyz,.105,.195);
                float2 dust=Grit(ray.xy*1.9+float2(-.021,.009)*_Seconds).rg;
                c+=(_Sodium.rgb*lamp*.86+float3(.35,.91,1)*beam*.44)*(.63+.57*dust.x+.24*dust.y);
                float2 screen=GetNormalizedScreenSpaceUV(f.pos);
                float2 delta=screen-float2(.635,.48);
                c*=1-.74*smoothstep(.074,.36,dot(delta,delta));
                float dusk=dot(c, float3(.28,.62,.1));
                c=lerp(c, (.52*c+.48*dusk)*float3(.046,.070,.078)*(.4+.6*smoothstep(.04,.62,screen.y)),_InMenu);
                c*=lerp(1, .049+.951*smoothstep(.125,.482,screen.x),_InMenu);
                float noise=frac(52.982*frac(dot(f.pos.xy,float2(.06711,.005837))+.119*floor(_Seconds*16)))-.5;
                c+=noise*(.0038+.022*sqrt(max(c,0)));
                return half4(max(c,0),1);
            }
            ENDHLSL
        }
    }
}
