Shader "DigAndWonder/EnemyWhiteCutout"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _CoverageTex ("Border-connected matte coverage", 2D) = "white" {}
        _FlashColor ("Damage flash color", Color) = (1,1,1,1)
        _FlashAmount ("Damage flash amount", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 texcoord : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 texcoord : TEXCOORD0; float4 worldPosition : TEXCOORD1; };
            sampler2D _MainTex;
            fixed4 _Color;
            sampler2D _CoverageTex;
            float4 _ClipRect;
            fixed4 _FlashColor;
            float _FlashAmount;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.worldPosition = v.vertex;
                o.color = v.color * _Color;
                o.texcoord = v.texcoord;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 texel = tex2D(_MainTex, i.texcoord);
                float coverage = tex2D(_CoverageTex, i.texcoord).r;
                // Undo white-matte contamination only on the silhouette edge.
                texel.rgb = saturate((texel.rgb - (1 - coverage)) / max(coverage, 0.01));
                texel.rgb = lerp(texel.rgb, _FlashColor.rgb, _FlashAmount);
                fixed4 c = texel * i.color;
                c.a *= coverage;
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
