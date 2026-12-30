// «Глина» из референса: весь мир — один цвет, тени уходят по палитре в насыщенный синий, а не в серый.
// Цвет вершины: a = 0 — тон палитры (r: 0 тёмный … 1 светлый), a = 1 — собственный цвет предмета.
// uv.x — насколько вершина подпрыгивает в такт музыке (−1 — вершину не красит _Color), uv.y — самосвечение.
// uv.z — слой фактуры из _Tex (0 — гладко), uv.w — повторов на метр (минус — рисунок поперёк). Развёртки нет: рисунок ложится по той грани, куда смотрит нормаль.
// SKIN_ON — тело и одежда героя: uv2 — развёртка из Blender, _Ov — рисунок поверх цвета, _Det — слой ткани и частота; для готовых моделей (Slots) _Det.z = 1 — картинка умножается на цвет вершины, _Det.w = 1 — прозрачное вырезается, _Det.z = 2 — в uv.z и uv.w лежат блеск и металл.
Shader "Mama/Clay"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) _Gloss ("Gloss", Float) = 0.12 _Flash ("Flash", Float) = 0 _Ov ("Overlay", 2D) = "black" {} _Det ("Detail", Vector) = (0,1,0,0) }
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "AutoLight.cginc"
    fixed4 _Color; float _Gloss, _Flash, _Beat;
    fixed4 _PalDark, _PalMid, _PalLight, _PalFog, _Mood; float4 _FogP; // _Mood — цветной свет дискотеки: rgb и сила
    // // начало, 1/длина, сила, нижняя дымка
    // Изгиб мира: дальше 15 м от камеры дорога уходит вбок и вверх-вниз. Игра при этом остаётся прямой.
    float4 _Bend, _BendO;
    void Bend(inout float4 v) { float3 w = mul(unity_ObjectToWorld, v).xyz; float d = max(0, w.z - _BendO.z - 15); w.xy += _Bend.xy * d * d; v = mul(unity_WorldToObject, float4(w, 1)); }
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; fixed4 color : COLOR; };
    ENDCG
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" } // рисунок материала считается от исходной точки вершины, а в склеенной пачке её уже нет
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodynlightmap novertexlight
            #pragma multi_compile_local _ SEE_ON
            #pragma multi_compile_local _ SKIN_ON
            #pragma require 2darray
            UNITY_DECLARE_TEX2DARRAY(_Tex); sampler2D _Ov; float4 _Det;
            #ifdef SEE_ON
            float4 _See; // куда смотрит камера; w — включено. Всё, что загораживает героя во дворе, тает в крапинку
            #endif
            struct v2f { float4 pos : SV_POSITION; float3 wn : TEXCOORD0; float3 wp : TEXCOORD1; float glow : TEXCOORD2; fixed4 vc : COLOR; SHADOW_COORDS(3) float3 tp : TEXCOORD4; float4 tn : TEXCOORD5; float2 uv2 : TEXCOORD6; };
            // Фактура: грань выбирается по нормали, производные считаются до выбора — на рёбрах нет швов. Второй, крупный замер ломает повторы.
            fixed3 Detail(float3 p, float4 n)
            {
                float lay = floor(abs(n.w) + 0.5); if (lay < 0.5) return fixed3(1, 1, 1); float3 a = abs(n.xyz), dx = ddx(p), dy = ddy(p); float2 u, ux, uy;
                if (a.y > a.x && a.y > a.z) { u = p.xz; ux = dx.xz; uy = dy.xz; } else if (a.x > a.z) { u = p.zy; ux = dx.zy; uy = dy.zy; } else { u = p.xy; ux = dx.xy; uy = dy.xy; }
                if (n.w < 0) { u = u.yx; ux = ux.yx; uy = uy.yx; }
                fixed3 d = _Tex.SampleGrad(sampler_Tex, float3(u, lay - 1), ux, uy).rgb * 2; fixed m = _Tex.SampleGrad(sampler_Tex, float3(u * 0.137 + 0.31, lay - 1), ux * 0.137, uy * 0.137).g * 2; return d * lerp(1, m, 0.42);
            }
            v2f vert (appdata v)
            {
                v2f o; float3 tp = v.vertex.xyz * abs(v.uv.w); v.vertex.y += max(0, v.uv.x) * _Beat; Bend(v.vertex); // рисунок — от исходной точки: ни изгиб, ни танец его не сдвигают
                o.pos = UnityObjectToClipPos(v.vertex); o.wn = UnityObjectToWorldNormal(v.normal); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.vc = fixed4(v.color.rgb * (v.uv.x < -0.5 ? fixed3(1,1,1) : _Color.rgb), v.color.a); o.glow = v.uv.y; o.uv2 = v.uv2;
                #ifdef SKIN_ON
                o.tp = float3(v.uv2 * _Det.y, 0); o.tn = _Det.z > 1.5 ? float4(v.uv.zw, 0, 0) : float4(0, 0, 1, _Det.x);
                #else
                o.tp = tp; o.tn = float4(v.normal, v.uv.w < 0 ? -v.uv.z : v.uv.z);
                #endif
                TRANSFER_SHADOW(o); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                #ifdef SEE_ON
                if (_See.w > 0) { float3 a = i.wp - _WorldSpaceCameraPos, b = _See.xyz - _WorldSpaceCameraPos; float bl = length(b), s = dot(a, b / bl); if (s < bl - 1.4) clip(length(a - b / bl * s) - 1.1 - 0.9 * frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715))))); }
                #endif
                float3 n = normalize(i.wn), l = normalize(_WorldSpaceLightPos0.xyz), v = normalize(_WorldSpaceCameraPos - i.wp);
                float sh = SHADOW_ATTENUATION(i);
                float lit = saturate(dot(n, l) * 0.62 + 0.38) * lerp(0.42, 1.0, sh);
                float L = saturate(lit * 0.74 + (n.y * 0.5 + 0.5) * 0.26);
                fixed3 tex = Detail(i.tp, i.tn); float t = i.vc.r * (0.40 + 0.60 * L) * dot(tex, fixed3(0.3, 0.55, 0.15));
                fixed3 ramp = t < 0.5 ? lerp(_PalDark.rgb, _PalMid.rgb, t * 2) : lerp(_PalMid.rgb, _PalLight.rgb, t * 2 - 1);
                fixed3 alb = i.vc.rgb;
                #ifdef SKIN_ON
                fixed4 ov = tex2D(_Ov, i.uv2); if (_Det.w > 0) { clip(ov.a - 0.5); ov.a = 1; } alb = lerp(alb, ov.rgb * lerp(fixed3(1,1,1), i.vc.rgb, saturate(_Det.z)), ov.a);
                #endif
                alb *= tex;
                fixed3 own = alb * lerp(fixed3(0.50, 0.60, 0.86), fixed3(1.06, 1.06, 1.06), L);
                float rim = pow(1 - saturate(dot(n, v)), 3);
                float hn = saturate(dot(n, normalize(l + v)));
                #ifdef SKIN_ON
                if (_Det.z > 1.5)
                {
                    // Готовые персонажи: шершавость ткани и металл из Blender. Металл отражает небо сверху и тёплую землю снизу, блик его же цвета.
                    float g = saturate(i.tn.x), me = saturate(i.tn.y), g2 = g * g, up = reflect(-v, n).y; float3 env = lerp(float3(0.30, 0.24, 0.24), float3(1.45, 1.42, 1.36), smoothstep(-0.35, 0.65, up)) + 0.55 * smoothstep(0.10, 0.02, abs(up - 0.18));
                    own = lerp(own, alb * env * lerp(0.72, 1.08, L), me) + pow(hn, lerp(9, 110, g2)) * (0.05 + 0.75 * g2) * sh * lerp(float3(1, 1, 1), alb * 2.2, me) + rim * (0.10 + 0.20 * g) * _PalLight.rgb;
                }
                else
                #endif
                own += rim * 0.22 * _PalLight.rgb + pow(hn, 28) * _Gloss * sh;
                fixed3 c = lerp(ramp, own, i.vc.a);
                c = lerp(c, max(c, i.vc.a > 0.5 ? alb : _PalLight.rgb), i.glow);
                c = lerp(c, dot(c, fixed3(0.3, 0.55, 0.15)) * _Mood.rgb * 1.5, _Mood.a * i.vc.a);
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
            #pragma multi_compile_local _ SKIN_ON
            sampler2D _Ov; float4 _Det;
            struct v2f { V2F_SHADOW_CASTER; float2 uv2 : TEXCOORD1; };
            v2f vert (appdata v) { v2f o; v.vertex.y += max(0, v.uv.x) * _Beat; Bend(v.vertex); o.uv2 = v.uv2; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag (v2f i) : SV_Target
            {
                #ifdef SKIN_ON
                if (_Det.w > 0) clip(tex2D(_Ov, i.uv2).a - 0.5);
                #endif
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
