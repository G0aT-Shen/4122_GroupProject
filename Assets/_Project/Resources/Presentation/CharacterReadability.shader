Shader "Whisper/Character Readability"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _MidtoneGamma ("Midtone lift", Range(0.5, 1)) = 0.82
        _BodyTint ("Body balance", Color) = (1, 1, 1, 1)
        _RimColor ("Inner edge light", Color) = (0.78, 0.81, 0.82, 1)
        _RimStrength ("Edge strength", Range(0, 1)) = 0.52
        _RimPixels ("Edge width in screen pixels", Range(0, 2)) = 0.85
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex ReadabilityVertex
            #pragma fragment ReadabilityFragment
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };
            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _BodyTint;
                half4 _RimColor;
                half _MidtoneGamma;
                half _RimStrength;
                float _RimPixels;
            CBUFFER_END

            Varyings ReadabilityVertex(Attributes input)
            {
                // Keep the engine's SpriteSkin, renderer tint and flip path intact.
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonUnlitVertex(input);
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }
            half4 ReadabilityFragment(Varyings input) : SV_Target
            {
                half4 source = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                // Work inside the authored alpha only: no enlarged geometry, halo or extra
                // renderer that can bypass a foreground object or interaction marker mask.
                float2 dx = ddx(input.uv) * _RimPixels;
                float2 dy = ddy(input.uv) * _RimPixels;
                half left = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv - dx).a;
                half right = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + dx).a;
                half above = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + dy).a;
                half below = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv - dy).a;
                half edge = saturate((source.a - min(min(left, right), min(above, below))) * 2);
                half litEdge = saturate((source.a - min(left, above)) * 2);
                half3 body = pow(max(source.rgb, 0.000001), _MidtoneGamma) * _BodyTint.rgb;
                half rim = edge * _RimStrength * lerp(0.45, 1, litEdge);
                half3 readable = lerp(body, _RimColor.rgb, rim);
                // Apply gameplay tint last, including hurt orange and the .42 hidden alpha.
                return half4(readable * input.color.rgb, source.a * input.color.a);
            }
            ENDHLSL
        }
    }
}
