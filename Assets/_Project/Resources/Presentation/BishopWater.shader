Shader "Whisper/Bishop Water"
{
    Properties
    {
        [HideInInspector] _Size ("World footprint", Vector) = (3,.65,0,0)
        [HideInInspector] _FlowDirection ("Flow direction", Vector) = (0,1,0,0)
        [HideInInspector] _Age ("Attack time", Float) = 0
        [HideInInspector] _Duration ("Lifetime", Float) = 5
        [HideInInspector] _Bell ("Bell wave", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex WaterVertex
            #pragma fragment WaterFragment
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                float4 _Size;
                float4 _FlowDirection;
                float _Age;
                float _Duration;
                float _Bell;
            CBUFFER_END

            Varyings WaterVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(.1031, .11369));
                p += dot(p, p.yx + 19.19);
                return frac((p.x + p.y) * p.x);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), f.x), f.y);
            }

            float Band(float distance, float width)
            {
                // A narrow antialias interval keeps the crest solid without a blurred halo.
                return 1 - smoothstep(width, width + .018, abs(distance));
            }

            half4 Tide(float2 p)
            {
                float2 flow = _FlowDirection.xy;
                float2 across = float2(flow.y, -flow.x);
                float along = dot(p, flow), crosswise = dot(p, across);
                float moving = along - _Age * .74;
                float warp = sin(crosswise * 4.7 + _Age * 1.9) * .065
                    + sin(crosswise * 10.2 - _Age * 2.4) * .027
                    + (Noise(float2(crosswise * 7.5, moving * 3.2)) - .5) * .12;
                float phase = frac((moving + warp) / .32);
                float ridge = min(phase, 1 - phase) * .32;
                float crest = Band(ridge, .012);
                float breaks = smoothstep(.28, .80, Noise(float2(crosswise * 12, moving * 5)));
                crest *= lerp(.06, 1, breaks);
                float undercurrent = Noise(float2(crosswise * 4.2 + _Age * .35, moving * 10));
                float glints = step(.85, Hash(floor(float2(crosswise * 32, moving * 36)))) * crest;
                float2 fromEdge = _Size.xy * .5 - abs(p);
                float edge = min(fromEdge.x, fromEdge.y);
                // Only the innermost few pixels feather; the authoritative rectangle stays legible.
                float shoreline = .008 + Noise(p * 17 + float2(_Age * .4, -_Age * .3)) * .025;
                float shore = smoothstep(shoreline, shoreline + .025, edge);
                float foam = Band(edge - .028, .012) * smoothstep(.35, .7, undercurrent);
                float fade = smoothstep(0, .28, _Age) * (1 - smoothstep(4.6, 5, _Age));
                float body = floor(undercurrent * 4) / 3;
                half3 color = lerp(half3(.025, .16, .19), half3(.075, .32, .34), body);
                color = lerp(color, half3(.25, .59, .60), crest * .80);
                color = lerp(color, half3(.62, .86, .79), saturate(foam * .7 + glints * .72));
                float alpha = lerp(.40, .79, saturate(crest + foam)) * shore * fade;
                return half4(color, alpha);
            }

            half4 Bell(float2 p)
            {
                float radius = length(p);
                float limit = _Size.x * .5;
                float2 direction = p / max(radius, .01);
                // Flowing irregularities break the concentric UI-ring silhouette.
                float disturbance = (Noise(direction * 8 + float2(_Age * 1.5, 0)) - .5) * .23
                    + sin(direction.x * 28 + direction.y * 17 - _Age * 8) * .035;
                float progress = saturate(_Age / max(.01, _Duration));
                float front = limit * saturate(progress / .70);
                float distance = radius + disturbance - front;
                float segmented = smoothstep(.24, .62, Noise(direction * 24 + _Age * 2));
                float lead = Band(distance, .035) * lerp(.4, 1, segmented);
                float second = Band(distance + .26 + disturbance * .4, .024) * segmented * .65;
                float third = Band(distance + .57 - disturbance * .7, .018) * (1 - segmented) * .48;
                float wake = (1 - smoothstep(.08, .20, distance)) * smoothstep(-.90, -.12, distance);
                float facets = Noise(p * float2(7, 10) - direction * _Age * 4);
                float droplets = step(.92, Hash(floor((p - direction * _Age * 2) * 28)))
                    * Band(distance - .11, .12) * segmented;
                float crest = saturate(lead + second + third);
                float fade = smoothstep(0, .07, progress) * (1 - smoothstep(.67, 1, progress));
                // The ripple never paints outside the radius used by the San and cover checks.
                float inside = 1 - smoothstep(limit - .045, limit, radius);
                half3 color = lerp(half3(.035, .23, .26), half3(.11, .43, .45), floor(facets * 3) / 2);
                color = lerp(color, half3(.37, .74, .72), crest);
                color = lerp(color, half3(.69, .9, .81), droplets * .65);
                float waveAlpha = saturate(wake * .28 + crest * .72 + droplets * .50) * fade * inside;
                // San is resolved across the whole radius on release. Show that impact immediately;
                // the travelling crests are only its watery aftermath, not a second damage front.
                float impact = 1 - smoothstep(.035, .18, _Age);
                float impactRim = Band(radius - limit + .07 + disturbance * .25, .026)
                    * lerp(.45, 1, segmented);
                float impactThreads = Band(sin(p.x * 6.4 + p.y * 9.1 + facets * 2) * .14, .012)
                    * step(.45, facets);
                float impactAlpha = (.065 + impactThreads * .19 + impactRim * .52) * impact * inside;
                half3 impactColor = lerp(half3(.09, .35, .38), half3(.43, .76, .72),
                    saturate(impactRim + impactThreads * .65));
                float alpha = impactAlpha + waveAlpha * (1 - impactAlpha);
                color = (impactColor * impactAlpha + color * waveAlpha * (1 - impactAlpha)) / max(alpha, .0001);
                return half4(color, alpha);
            }

            half4 WaterFragment(Varyings input) : SV_Target
            {
                float2 p = (input.uv - .5) * _Size.xy;
                // World-sized pixel cells preserve detail at every footprint size; there is no enlarged bitmap.
                p = (floor(p * 64) + .5) / 64;
                return _Bell > .5 ? Bell(p) : Tide(p);
            }
            ENDHLSL
        }
    }
}
