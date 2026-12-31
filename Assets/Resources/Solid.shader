// Superficies del mapa: hormigon, chapa pintada y edificios, con relieve, desgaste y reflejos.
Shader "Voltaje/Solid"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Emit ("Emision", Color) = (0,0,0,0)
        _Grid ("0 liso, 1 hormigon, 2 chapa, 3 edificio", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows nolightmap nodynlightmap nodirlightmap exclude_path:deferred
        #pragma target 3.0
        sampler2D _Detalle, _DetalleN;
        float4 _Color;
        float4 _Emit;
        float _Grid;
        struct Input { float3 worldPos; float3 worldNormal; INTERNAL_DATA };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 N = WorldNormalVector(IN, float3(0,0,1)), T = WorldNormalVector(IN, float3(1,0,0)), B = WorldNormalVector(IN, float3(0,1,0)), n = abs(N), p = IN.worldPos;
            float3 du = n.y > 0.6 ? float3(1,0,0) : n.x > n.z ? float3(0,0,1) : float3(1,0,0), dv = n.y > 0.6 ? float3(0,0,1) : float3(0,1,0);
            float2 uv = float2(dot(p, du), dot(p, dv));
            float on = saturate(_Grid), metal = step(1.5, _Grid) * step(_Grid, 2.5), city = step(2.5, _Grid);
            float4 big = tex2D(_Detalle, uv * 0.085), fine = tex2D(_Detalle, uv * 0.62 + 0.31);
            float2 bump = (tex2D(_DetalleN, uv * 0.62 + 0.31).xy * 2 - 1) * lerp(0.55, 0.12, metal) + (tex2D(_DetalleN, uv * 2.6).xy * 2 - 1) * lerp(0.3, 0.05, metal);
            // Juntas biseladas entre paneles de 2 m
            float2 c = uv * 0.5, f = frac(c) - 0.5, e = 0.5 - abs(f), w = fwidth(c) + 1e-4;
            float2 l = 1 - smoothstep(0.004, 0.011 + w, e);
            float seam = max(l.x, l.y) * saturate(1.4 - max(w.x, w.y) * 6);
            float2 sg = float2(f.x < 0 ? -1.0 : 1.0, f.y < 0 ? -1.0 : 1.0); // sign() no compila en GLES3
            bump += sg * l * float2(1,1) * 0.9 * (1 - saturate(max(w.x, w.y) * 20));
            float tone = frac(sin(dot(floor(c), float2(12.7, 78.2))) * 437.5) - 0.5;
            // Remaches de la chapa
            float2 rv = abs(e - 0.045); float rd = length(rv), rivet = metal * (1 - smoothstep(0.010, 0.014, rd));
            bump += metal * (e - 0.045) * -sg * 60 * (1 - smoothstep(0.012, 0.014, rd));
            float3 col = _Color.rgb;
            float dirt = smoothstep(0.42, 0.78, big.r) * 0.5 + smoothstep(0.55, 0.9, fine.r) * 0.25;
            float3 conc = col * lerp(0.82, 1.14, fine.g) * (1 + tone * 0.13) * (1 - dirt * 0.42) * (1 - seam * 0.62);
            float rough = lerp(0.16, 0.34, fine.g);
            float worn = n.y > 0.6 ? smoothstep(0.35, 0.65, 1 - big.r) : 0; // suelo pulido por el paso
            float sm = lerp(rough, 0.58 - fine.b * 0.2, worn * 0.8);
            float chip = metal * smoothstep(0.66, 0.70, fine.r * 0.75 + big.g * 0.12 + max(l.x, l.y) * 0.16 + fine.b * 0.2);
            float3 paint = lerp(col * (1 + tone * 0.08) * (1 - dirt * 0.3), float3(0.36, 0.34, 0.32), chip) * (1 - seam * 0.5);
            o.Albedo = lerp(col, lerp(conc, paint, metal), on);
            o.Metallic = metal * max(chip * 0.9, 0.12);
            o.Smoothness = lerp(0.45, lerp(sm, lerp(0.62, 0.5, chip) - fine.b * 0.25 - dirt * 0.2, metal), on) * (1 - seam * 0.5 * on);
            o.Occlusion = 1 - seam * 0.6 * on;
            // Edificios lejanos con ventanas
            float2 q = uv / float2(1.7, 2.6), k = floor(q), r = frac(q);
            float win = city * step(n.y, 0.6) * step(0.18, r.x) * step(r.x, 0.82) * step(0.25, r.y) * step(r.y, 0.8), lit = step(0.72, frac(sin(dot(k, float2(41.3, 289.1))) * 4375.5));
            o.Albedo = lerp(o.Albedo, float3(0.03, 0.045, 0.06), win); o.Smoothness = lerp(o.Smoothness, 0.9, win);
            o.Emission = _Emit.rgb * 2.6 + win * lit * float3(1.1, 0.72, 0.36);
            float3 g = du * bump.x + dv * bump.y; g *= on * (1 - city);
            o.Normal = normalize(float3(dot(g, T), dot(g, B), 1));
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}