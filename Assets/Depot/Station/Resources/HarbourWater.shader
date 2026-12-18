Shader "Depot/River at midnight"
{
    Properties { _Grain("Weather", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Geometry+20" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "River"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Vertex { float3 pos : POSITION; float2 finish : TEXCOORD0; };
            struct Pixel { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float sky : TEXCOORD1; };
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            CBUFFER_START(UnityPerMaterial)
                float _Seconds, _Surge;
            CBUFFER_END

            Pixel Vert(Vertex v)
            {
                Pixel o;
                o.sky = v.finish.x;
                o.world = o.sky > .5 ? _WorldSpaceCameraPos + v.pos : TransformObjectToWorld(v.pos);
                o.pos = TransformWorldToHClip(o.world);
                if (o.sky > .5)
                {
                    #if UNITY_REVERSED_Z
                        o.pos.z = 0;
                    #else
                        o.pos.z = o.pos.w;
                    #endif
                }
                return o;
            }

            // The moon is west of the station. Both the sky and the streak
            // under the moored ferry use the same direction.
            static const float3 Moon = float3(-.924, .254, .287);
            static const float3 Horizon = float3(.033,.071,.091);

            float3 Night(float3 view)
            {
                float2 uv = view.xz * (.51 / max(.06, view.y + .22));
                float a = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, uv*.58 + _Seconds*.0025).r;
                float b = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, uv + _Seconds*.0016).r;
                float smoke = smoothstep(.34,.72,.68*a + .32*b);
                float disc = length(view-Moon);
                float3 colour = lerp(Horizon, float3(.001,.006,.017), smoothstep(.03,.46,view.y));
                colour += float3(.028,.046,.069) * smoke * smoothstep(.05,.4,view.y);
                colour += float3(.39,.55,.72) * exp2(-disc*12) * (1.0 - smoke*.7);
                colour += float3(1.16,1.42,1.68) * (1 - smoothstep(.045,.047,disc)) * (1.0 - smoke*.56);
                return colour;
            }

            half4 Frag(Pixel f) : SV_Target
            {
                float3 eye = GetWorldSpaceNormalizeViewDir(f.world);
                if (f.sky > .5) return half4(Night(-eye),1);

                // Keep the shared ticket desk and the boarding animation dry.
                if (max(abs(f.world.x),abs(f.world.z)) < 5.0) discard;
                float2 at = f.world.xz;
                float2 uv = float2(at.x*.8 - at.y*.6, at.y*.8 + at.x*.6);
                float t = _Seconds;
                float3 a = SAMPLE_TEXTURE2D(_Grain,sampler_Grain, uv * float2(.29,.12) + float2(-.076,.023)*t).rgb;
                float3 b = SAMPLE_TEXTURE2D(_Grain,sampler_Grain, uv.yx * float2(.168,.61) + float2(.02,.088)*t).rgb;
                float2 slope = float2(a.x-b.r, b.r+a.x-1) * .34 + (float2(a.g,b.g)-.5)*.084;
                slope.x += sin(uv.x*4.4-t*3.1 + b.r*7)*.043;
                slope.y += sin(uv.y*8.2+t*2.7 + a.r*9)*.039;
                float3 normal = normalize(float3(slope.x,1,slope.y));
                float3 mirror = reflect(-eye,normal);
                float distanceToEye = length(_WorldSpaceCameraPos-f.world);
                float grazing = pow(saturate(1-dot(eye,normal)),3);
                float moon = saturate(dot(mirror,Moon));
                float3 water = lerp(float3(.003,.020,.023),float3(.017,.103,.119),_Surge);
                water *= .56+.94*b.r;
                water += Horizon * (.23 + grazing*.89);
                water += float3(.30,.48,.73) * (pow(moon,121)*.86 + pow(moon,14)*.095);
                // The distant opposite bank reflects in long, broken bars.
                float band = abs(frac((mirror.x*5.7+mirror.z*9.3)+.14*a.b)-.5);
                water += float3(.83,.27,.059) * pow(1-saturate(band*3.2),4)
                    * smoothstep(.70,.96,b.r+.12*a.r) * smoothstep(4,17,distanceToEye);

                InputData inputData = (InputData)0;
                inputData.positionWS = f.world;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(f.pos);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light lamp = GetAdditionalLight(lightIndex, f.world, half4(1,1,1,1));
                    float spec = pow(saturate(dot(mirror,lamp.direction)),47);
                    float scatter = .011 + _Surge*.026;
                    water += lamp.color * min(2.4, lamp.distanceAttenuation) * (spec*.57 + scatter);
                LIGHT_LOOP_END
                float foam = smoothstep(.72,.875, a.r*.56 + b.r*.44 + .084*(b.g-.5));
                water += float3(.20,.41,.42)*foam*(.34+_Surge);
                return half4(lerp(water,Horizon,smoothstep(18,55,distanceToEye)),1);
            }
            ENDHLSL
        }
    }
}
