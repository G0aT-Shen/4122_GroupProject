Shader "Whisper/Dash Echo"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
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
            #pragma vertex EchoVertex
            #pragma fragment EchoFragment
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; UNITY_SKINNED_VERTEX_INPUTS };
            struct Varyings { COMMON_2D_OUTPUTS half4 color : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            Varyings EchoVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonUnlitVertex(input);
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }
            half4 EchoFragment(Varyings input) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                float2 dx = ddx(input.uv);
                float2 dy = ddy(input.uv);
                half nearby = min(min(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv - dx).a,
                                      SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + dx).a),
                                  min(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv - dy).a,
                                      SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + dy).a));
                half edge = saturate((alpha - nearby) * 2);
                // Keep the original silhouette and weapon; lift only its inner edge.
                half3 tint = lerp(input.color.rgb * .48, half3(.58, .94, .85), edge * .7);
                return half4(tint, alpha * input.color.a * lerp(.62, 1, edge));
            }
            ENDHLSL
        }
    }
}
