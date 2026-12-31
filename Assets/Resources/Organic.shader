// Equipo, tela y metal: acabado fisico, desgaste en los cantos, dibujos de skin y sangre que lo empapa.
Shader "Voltaje/Organic"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _ColorB ("Color dibujo", Color) = (0,0,0,1)
        _ColorC ("Color dibujo 2", Color) = (0,0,0,1)
        _Emit ("Emision", Color) = (0,0,0,0)
        _Metal ("Metal", Range(0,1)) = 0
        _Smooth ("Pulido", Range(0,1)) = 0.4
        _Wear ("Desgaste", Range(0,1)) = 0.5
        _Fiber ("Tejido", Range(0,1)) = 0
        _Brush ("Cepillado", Range(0,1)) = 0
        _Patron ("Dibujo", Float) = 0
        _Glow ("Brillo del dibujo", Float) = 0
        _Soak ("Empapado", Range(0,1)) = 0
        _Rest ("Forma en reposo", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard vertex:vert fullforwardshadows nolightmap nodynlightmap nodirlightmap exclude_path:deferred
        #pragma target 3.5
        sampler2D _Detalle, _DetalleN;
        half4 _Color, _ColorB, _ColorC, _Emit;
        half _Metal, _Smooth, _Wear, _Fiber, _Brush, _Patron, _Glow, _Soak, _Rest;
        struct Input { float3 worldPos; float3 op; float3 on; float3 tn; float edge; };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.op = v.vertex.xyz; o.on = v.normal; o.tn = v.tangent.xyz; o.edge = 1 - v.color.r; if (_Rest > .5) { o.op = v.texcoord1.xyz; o.on = v.texcoord2.xyz; o.tn = v.texcoord3.xyz; o.edge = 0; } }
        float3 sn (float3 v) { return v / max(length(v), 1e-4); }
        float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.55); }
        float3 pattern (float2 q, float n1, out float glow)
        {
            glow = 0; float3 a = _Color.rgb, b = _ColorB.rgb, c = _ColorC.rgb;
            if (_Patron < 1.5) { float2 g = floor(q * 95) / 95; float m = tex2Dlod(_Detalle, float4(g * 2.2, 0, 2)).r, m2 = tex2Dlod(_Detalle, float4(g * 2.9 + 0.4, 0, 2)).r; return m > 0.54 ? b : m2 > 0.58 ? c : a; }
            if (_Patron < 2.5) { float s = frac((q.x + q.y * 0.7) * 15); float t = frac((q.x + q.y * 0.7) * 3); return t > 0.45 ? (s > 0.5 ? b : a) : a; }
            if (_Patron < 3.5) { float2 h = q * 48; h.y *= 1.1547; h.x += 0.5 * fmod(abs(floor(h.y)), 2); float2 r = abs(frac(h) - 0.5); float e = max(r.x, r.y * 0.9 + r.x * 0.4); glow = smoothstep(0.42, 0.47, e); return lerp(lerp(a, c, step(0.72, hash(floor(h)))), b, glow); }
            if (_Patron < 4.5) { float2 h = q * 150; float k = fmod(abs(floor(h.x) + floor(h.y)), 2); return lerp(a, b, k * 0.8 + 0.2 * frac(k > 0 ? h.x : h.y)); }
            if (_Patron < 5.5) { float y = q.y + (tex2D(_Detalle, q * 1.6).r - 0.5) * 0.17, d = abs(frac(y * 13) - 0.5); glow = 1 - smoothstep(0.02, 0.075, d); return lerp(a, b, glow); }
            if (_Patron < 6.5) return lerp(a, b, smoothstep(-0.12, 0.45, q.x + (n1 - 0.5) * 0.12));
            float v = tex2D(_Detalle, q * 2.6).r + n1 * 0.2; glow = 1 - smoothstep(0.0, 0.025, abs(v - 0.6)); return lerp(a, b, glow);   // vetas
        }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 p = IN.op, n = sn(IN.on), t = sn(IN.tn), bt = cross(n, t), w = pow(abs(n), 4); w /= max(w.x + w.y + w.z, 1e-4);
            float3 q = p * 3.1;
            float4 d = tex2D(_Detalle, q.zy) * w.x + tex2D(_Detalle, q.xz + 0.37) * w.y + tex2D(_Detalle, q.xy + 0.71) * w.z;
            float2 a = (tex2D(_DetalleN, q.zy * 2).xy * 2 - 1) * w.x, b = (tex2D(_DetalleN, q.xz * 2 + 0.37).xy * 2 - 1) * w.y, c = (tex2D(_DetalleN, q.xy * 2 + 0.71).xy * 2 - 1) * w.z;
            float3 g = float3(b.x + c.x, a.y + c.y, a.x + b.y) * (0.16 + _Fiber * 0.35) * (1 - _Metal * 0.7);
            float3 col = _Color.rgb; float glow = 0;
            if (_Patron > 0.5 && _Patron < 7.5) col = pattern(float2(p.z + p.x * 0.45, p.y + p.x * 0.45), d.r, glow);
            // Ropa de superviviente: 8 cuadros, 9 tela lisa; las dos con mugre
            if (_Patron > 7.5)
            {
                float2 f = abs(n.x) > 0.6 ? p.zy : abs(n.y) > 0.6 ? p.xz : p.xy;
                if (_Patron < 8.5) { float2 k = step(0.5, frac(f * 7.5)), l = step(0.86, frac(f * 7.5 + 0.3)); col = lerp(col, _ColorB.rgb, (k.x + k.y) * 0.5); col = lerp(col, _ColorC.rgb, max(l.x, l.y) * 0.45); }
                float mud = smoothstep(0.45, 0.8, d.r * 0.7 + tex2D(_Detalle, f * 0.9 + 0.2).r * 0.5 - 0.12); col = lerp(col, float3(0.055, 0.042, 0.03), mud * 0.55);
            }
            // Tejido
            float2 th = (abs(n.x) > 0.6 ? p.zy : abs(n.y) > 0.6 ? p.xz : p.xy) * 520; float wv = sin(th.x) * sin(th.y) * saturate(1.5 - fwidth(th.x));
            col *= 1 + _Fiber * wv * 0.35; col *= lerp(0.86, 1.1, d.g);
            float br = tex2D(_Detalle, float2(p.z * 1.2, (p.y + p.x) * 26)).g - 0.5;
            float wear = saturate(smoothstep(0.35, 0.75, IN.edge * (0.45 + d.r * 0.75)) + smoothstep(0.62, 0.95, d.b) * 0.55) * _Wear;
            col = lerp(col, float3(0.52, 0.51, 0.49), wear);
            float sm = _Smooth + br * 0.22 * _Brush - d.r * 0.12 + (1 - d.g) * 0.05;
            // Sangre: chorretones hacia abajo
            float3 k = p * float3(1.9, 0.75, 1.9); float m = tex2D(_Detalle, k.zy + k.x).r * 0.62 + tex2D(_Detalle, k.xy * 2.7 + k.z).r * 0.3 + d.g * 0.08;
            float soak = smoothstep(0.86 - _Soak * 0.62, 0.92 - _Soak * 0.62, m) * step(0.001, _Soak);
            o.Albedo = lerp(col, float3(0.085, 0.0022, 0.003) * (0.6 + d.r * 0.8), soak * 0.95);
            o.Metallic = lerp(lerp(_Metal, 0.8, wear), 0, soak);
            o.Smoothness = saturate(lerp(lerp(sm, 0.66, wear), 0.88, soak));
            // Las piezas diminutas no deben centellear
            float px = length(fwidth(IN.on)) + IN.edge * 0.35; o.Smoothness *= 1 - 0.55 * saturate(px * 1.6);
            o.Occlusion = lerp(0.75, 1, d.a);
            o.Emission = _Emit.rgb + _ColorB.rgb * glow * _Glow * (1 - soak);
            o.Normal = normalize(float3(dot(g, t), dot(g, bt), 1));
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}