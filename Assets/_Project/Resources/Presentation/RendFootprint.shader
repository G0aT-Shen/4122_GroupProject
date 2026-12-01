Shader "Whisper/Rend Footprint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Rend texture", 2D) = "white" {}
        _StrikeOrigin ("Strike origin", Vector) = (0,0,0,0)
        _StrikeDirection ("Strike direction", Vector) = (1,0,0,0)
        _StrikeReach ("Forward circle offset", Float) = 1.2
        _StrikeRadius ("Circle radius", Float) = 1.05
        _CosHalfArc ("Cosine of half arc", Float) = 0.5735764
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; float2 world:TEXCOORD1; };
            sampler2D _MainTex;
            float4 _StrikeOrigin, _StrikeDirection;
            float _StrikeReach, _StrikeRadius, _CosHalfArc;
            v2f vert(appdata v)
            {
                v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color;
                o.world=mul(unity_ObjectToWorld,v.vertex).xy; return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float2 fromOrigin=i.world-_StrikeOrigin.xy;
                float2 fromCircle=fromOrigin-_StrikeDirection.xy*_StrikeReach;
                clip(_StrikeRadius*_StrikeRadius-dot(fromCircle,fromCircle));
                clip(dot(fromOrigin,_StrikeDirection.xy)-length(fromOrigin)*_CosHalfArc);
                return tex2D(_MainTex,i.uv)*i.color;
            }
            ENDHLSL
        }
    }
}
