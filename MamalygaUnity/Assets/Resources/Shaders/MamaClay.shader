// «Глина» из референса: весь мир — один цвет, тени уходят по палитре в насыщенный синий, а не в серый.
// Цвет вершины: a = 0 — тон палитры (r: 0 тёмный … 1 светлый), a = 1 — собственный цвет предмета.
// uv.x — насколько вершина подпрыгивает в такт музыке, uv.y — самосвечение.
Shader "Mama/Clay"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) _Gloss ("Gloss", Float) = 0.12 _Flash ("Flash", Float) = 0 }
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "AutoLight.cginc"
    fixed4 _Color; float _Gloss, _Flash, _Beat;
    fixed4 _PalDark, _PalMid, _PalLight, _PalFog; float4 _FogP; // начало, 1/длина, сила, нижняя дымка
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
    ENDCG
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodynlightmap novertexlight
            struct v2f { float4 pos : SV_POSITION; float3 wn : TEXCOORD0; float3 wp : TEXCOORD1; float glow : TEXCOORD2; fixed4 vc : COLOR; SHADOW_COORDS(3) };
            v2f vert (appdata v)
            {
                v2f o; v.vertex.y += v.uv.x * _Beat;
                o.pos = UnityObjectToClipPos(v.vertex); o.wn = UnityObjectToWorldNormal(v.normal); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.vc = v.color; o.glow = v.uv.y; TRANSFER_SHADOW(o); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.wn), l = normalize(_WorldSpaceLightPos0.xyz), v = normalize(_WorldSpaceCameraPos - i.wp);
                float sh = SHADOW_ATTENUATION(i);
                float lit = saturate(dot(n, l) * 0.62 + 0.38) * lerp(0.42, 1.0, sh);
                float L = saturate(lit * 0.74 + (n.y * 0.5 + 0.5) * 0.26);
                float t = i.vc.r * (0.40 + 0.60 * L);
                fixed3 ramp = t < 0.5 ? lerp(_PalDark.rgb, _PalMid.rgb, t * 2) : lerp(_PalMid.rgb, _PalLight.rgb, t * 2 - 1);
                fixed3 alb = i.vc.rgb * _Color.rgb;
                fixed3 own = alb * lerp(fixed3(0.50, 0.60, 0.86), fixed3(1.06, 1.06, 1.06), L);
                float rim = pow(1 - saturate(dot(n, v)), 3);
                own += rim * 0.22 * _PalLight.rgb + pow(saturate(dot(n, normalize(l + v))), 28) * _Gloss * sh;
                fixed3 c = lerp(ramp, own, i.vc.a);
                c = lerp(c, max(c, i.vc.a > 0.5 ? alb : _PalLight.rgb), i.glow);
                float f = saturate((distance(_WorldSpaceCameraPos, i.wp) - _FogP.x) * _FogP.y) * _FogP.z;
                c = lerp(c, _PalFog.rgb, f);
                return fixed4(lerp(c, fixed3(1,1,1), _Flash), 1);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert (appdata v) { v2f o; v.vertex.y += v.uv.x * _Beat; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag (v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
