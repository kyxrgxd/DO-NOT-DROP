Shader "Depot/Enamel"
{
    Properties
    {
        _Grain("Weathering", 2D) = "gray" {}
        _StationFog("Fog in linear space", Vector) = (.0065,.015,.022,.0056)
        [Toggle] _DeskLighting("Use baked desk light", Float) = 0
        _StationAmbient("Ambient multiplier", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Station"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct StationVertex
            {
                float3 pos : POSITION;
                half3 normal : NORMAL;
                half4 tint : COLOR;
                float2 finish : TEXCOORD0;
                half3 baked : TEXCOORD1;
            };

            struct StationPixel
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 albedo : TEXCOORD2;
                float2 finish : TEXCOORD3;
                half3 baked : TEXCOORD4;
            };

            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            CBUFFER_START(UnityPerMaterial)
                float4 _StationFog;
                float _StationAmbient;
                float _DeskLighting;
            CBUFFER_END

            StationPixel Vert(StationVertex v)
            {
                StationPixel f;
                f.world = TransformObjectToWorld(v.pos);
                f.pos = TransformWorldToHClip(f.world);
                f.normal = TransformObjectToWorldNormal(v.normal);
                f.albedo = SRGBToLinear(v.tint.rgb);
                f.finish = v.finish;
                f.baked = _DeskLighting > .5 ? v.baked : half3(0,0,0);
                return f;
            }

            // World-space ceramic panels, staggered on walls. A thin rolled lip picks up moving lights.
            void Ceramic(float2 uv, bool floorTile, float3 axis, inout half3 colour, inout half3 normal)
            {
                float2 tile = uv * (floorTile ? float2(2,2) : float2(2,4));
                float2 pixel = max(fwidth(tile), 0.0005);
                if (!floorTile) tile.x += .5 * frac(floor(tile.y) * .5) * 2;
                float2 cell = floor(tile);
                float2 local = frac(tile) - .5;
                float2 edge = .5 - abs(local);
                float2 lip = saturate((.03 - edge) * 40) * sign(local) * saturate(1 - pixel * 11);
                float2 seam = saturate((.009 - edge) / pixel + .5);
                float variation = frac(52.982 * frac(dot(cell, float2(.06711, .005837))));
                colour *= (.89 + .18 * variation) * (1 - .63 * max(seam.x, seam.y));
                if (floorTile)
                {
                    float corner = smoothstep(.91-pixel.x, .91+pixel.x, abs(local.x)+abs(local.y));
                    colour *= 1 - .56 * corner;
                    colour *= .94 + .12 * frac(.5 * (cell.x + cell.y));
                }
                normal = normalize(normal + .32 * (axis * lip.x + (floorTile ? float3(0,0,1) : float3(0,1,0)) * lip.y));
            }

            // Repeat in world metres, with mip-sized antialiasing on seams and fine ornament.
            void InteriorFinish(float kind, float2 uv, half3 grit, half3 streak, inout half3 colour)
            {
                if (kind < 5.5) // Stained boards
                {
                    float2 board = uv * float2(5, .82);
                    board.y += frac(floor(board.x)*.37);
                    float2 cell = floor(board);
                    float2 gap = .5-abs(frac(board)-.5);
                    float2 pixel = max(fwidth(uv)*float2(5,.82), .0005);
                    float2 edge = saturate((float2(.009,.002)-gap)/pixel + .5);
                    float dye = frac(52.982 * frac(dot(cell,float2(.06711,.005837))));
                    colour *= (.73+.48*dye+.49*(streak.g-.5)) * (1-.76*max(edge.x,edge.y));
                }
                else if (kind < 6.5) // Paired leaves around a pointed rosette
                {
                    float2 grid = uv * float2(3.2, 2.2);
                    float fade = saturate(1 - length(fwidth(grid))*4);
                    grid.x += frac(floor(grid.y)*.5);
                    float2 q = abs(frac(grid)-.5);
                    float petal = abs(q.x + q.y*.71 - .20);
                    float leaf = length((q-float2(.267,.096))*float2(1,1.8));
                    float ink = max(1-smoothstep(.017,.036,petal), 1-smoothstep(.055,.078,leaf));
                    ink += 1-smoothstep(.068,.091,q.x+q.y*.64);
                    float stripe = smoothstep(.468,.49,q.x);
                    colour *= 1 - (.51*ink+.21*stripe)*fade;
                    float damp = streak.r+.17*(grit.g-.5);
                    colour *= 1 - .49*smoothstep(.59,.77,damp);
                    // Long tears expose the dusty plaster instead of painting through it.
                    float tear = smoothstep(.765,.79,damp+.15*(grit.r-.5));
                    colour = lerp(colour,half3(.24,.205,.168),tear);
                }
                else if (kind < 7.5) // Woven diamonds
                {
                    float2 grid = uv*2.7;
                    float2 q = abs(frac(grid)-.5);
                    float d = q.x+q.y;
                    float knot = 1-smoothstep(.025,.055,abs(d-.43));
                    float core = 1-smoothstep(.10,.145,d);
                    float fade = saturate(1 - length(fwidth(grid))*3);
                    colour = lerp(colour,half3(.66,.32,.115),fade*(knot+core));
                    colour *= 1 - .69*smoothstep(.56,.78,grit.r+.13*(grit.g-.5));
                    colour *= 1 - .55*fade*smoothstep(.66,.77,d);
                }
                else // Waxed hospital lino
                {
                    float2 grid = uv*1.35;
                    float2 q = .5-abs(frac(grid)-.5);
                    float2 seam = saturate((.003-q)/max(fwidth(grid),.0005)+.5);
                    float dark = frac(dot(floor(grid),float2(.5,.5)))*2;
                    colour *= lerp(half3(1,1,1),half3(.46,.61,.62),dark)*(1-.67*max(seam.x,seam.y));
                    colour *= 1 - .42*smoothstep(.63,.78,streak.r+.28*(grit.b-.5));
                }
            }

            half4 Frag(StationPixel f) : SV_Target
            {
                float3 p = f.world;
                half3 n = normalize(f.normal);
                half3 surface = f.albedo;
                float kind = f.finish.x;
                bool floorTile = abs(kind-2) < .1;
                bool wallTile = abs(kind-3) < .1;
                bool metal = abs(kind-1) < .1;
                bool plaster = kind > 3.9;
                bool horizontal = abs(n.y) > .71;
                bool side = abs(n.x) > abs(n.z);
                float3 axis = side && !horizontal ? float3(0,0,1) : float3(1,0,0);
                float2 uv = horizontal ? p.xz : float2(dot(axis,p),p.y);
                half3 grit = SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv * .54).rgb;
                half3 streak = SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv * float2(.73,.097)).rgb;
                if (floorTile || wallTile) Ceramic(uv, floorTile, axis, surface,n);
                if (kind > 4.9 && kind < 8.1) InteriorFinish(kind, uv, grit, streak, surface);
                half wear = lerp(.28,.65,plaster || wallTile || floorTile);
                surface *= 1.0 + wear * (grit.r - .5 + .55 * (grit.g - .5));
                surface *= 1.0 - wear * saturate((streak.r-.55)*1.95);
                surface *= 1.0 - .35 * saturate((grit.b-.80)*7) * saturate((streak.r-.45)*5);
                if (floorTile)
                {
                    n.xz += (grit.rg-.5)*.064;
                    n = normalize(n);
                }

                InputData inputData = (InputData)0;
                inputData.positionWS = p;
                inputData.normalWS = n;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(p);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(f.pos);
                half3 eye = inputData.viewDirectionWS;
                half ao = 1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    ao = SampleAmbientOcclusion(inputData.normalizedScreenSpaceUV);
                #endif
                half footer = saturate((.64-p.y)*1.7);
                ao *= 1 - .19*footer;
                half3 lightSum = surface * half3(.039,.060,.076) * (.83 + .28*n.y) * _StationAmbient;
                half lacquer = metal ? .48 : (plaster ? .008 : (floorTile ? .21 : .072));
                if (abs(kind-8)<.1) lacquer = .32;
                if (abs(kind-5)<.1) lacquer = .098;
                half3 specColor = metal ? lerp(surface,1,.43) : half3(.8,.87,1);
                half gloss = metal ? 74 : (floorTile ? 55 : 31);
                half fresnel = pow(1-saturate(dot(n,eye)),4);
                lightSum += f.baked * surface;
                lightSum += .022 * fresnel * specColor;

                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light lamp = GetAdditionalLight(lightIndex, p, half4(1,1,1,1));
                    half ndl = saturate(dot(n,lamp.direction));
                    half3 h = SafeNormalize(eye + lamp.direction);
                    half highlight = pow(saturate(dot(h,n)),gloss*(.55+grit.r));
                    half falloff = min(5.5, lamp.distanceAttenuation) * lamp.shadowAttenuation;
                    lightSum += lamp.color * falloff * (surface * (.04+.72*ndl) +
                        specColor * highlight * lacquer * (.65 + fresnel) * saturate(ndl * 4));
                LIGHT_LOOP_END

                half3 radiance = lightSum * ao + f.albedo * f.finish.y;
                float distanceToEye = distance(p,_WorldSpaceCameraPos);
                // Keep one corridor legible, with silhouettes fading at the far end of the line.
                float fog = exp2(-_StationFog.w * distanceToEye * distanceToEye);
                return half4(lerp(_StationFog.rgb,radiance,fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
    }
}
