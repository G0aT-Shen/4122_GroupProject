Shader "Whisper/SpawnReveal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        _Reveal ("Reveal", Range(0,1)) = 1
        _Bottom ("Local bottom", Float) = 0
        _Height ("Local height", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnitySprites.cginc"
            float _Reveal, _Bottom, _Height;
            struct reveal_v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; float height:TEXCOORD1; };
            reveal_v2f vert(appdata_t input)
            {
                v2f sprite=SpriteVert(input);
                reveal_v2f output;
                output.vertex=sprite.vertex; output.uv=sprite.texcoord; output.color=sprite.color;
                output.height=(input.vertex.y-_Bottom)/max(_Height,.001);
                return output;
            }
            fixed4 frag(reveal_v2f input):SV_Target
            {
                clip(_Reveal-input.height+.00001);
                fixed4 color=SampleSpriteTexture(input.uv)*input.color;
                color.rgb*=color.a;
                return color;
            }
            ENDCG
        }
    }
}
