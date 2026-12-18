// 3D-текст: единый контур, вычисленный по альфе атласа (без восьми копий и проблем порядка отрисовки).
Shader "Mamalyga/Text3D"
{
    Properties
    {
        _MainTex ("Font Texture", 2D) = "white" {}
        _OutlineColor ("Outline", Color) = (0.08,0.42,0.68,1)
        _Outline ("Outline width (texels)", Float) = 2.2
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Lighting Off Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_ST; float4 _MainTex_TexelSize; fixed4 _OutlineColor; float _Outline;
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color; o.uv = TRANSFORM_TEX(v.uv, _MainTex); return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).a;
                float2 d = _MainTex_TexelSize.xy * _Outline;
                float o = 0;
                o = max(o, tex2D(_MainTex, i.uv + float2( d.x, 0)).a); o = max(o, tex2D(_MainTex, i.uv + float2(-d.x, 0)).a);
                o = max(o, tex2D(_MainTex, i.uv + float2(0,  d.y)).a); o = max(o, tex2D(_MainTex, i.uv + float2(0, -d.y)).a);
                o = max(o, tex2D(_MainTex, i.uv + d * 0.707).a); o = max(o, tex2D(_MainTex, i.uv - d * 0.707).a);
                o = max(o, tex2D(_MainTex, i.uv + float2(d.x, -d.y) * 0.707).a); o = max(o, tex2D(_MainTex, i.uv + float2(-d.x, d.y) * 0.707).a);
                float outline = _OutlineColor.a > 0.01 ? o : 0;
                fixed3 c = lerp(_OutlineColor.rgb, i.color.rgb, saturate(a * 1.4));
                return fixed4(c, i.color.a * max(a, outline));
            }
            ENDCG
        }
    }
}
