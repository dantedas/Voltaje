// Carne, vísceras y hueso: tejido con fibras, vasos y grasa, película de sangre encima y formas irregulares.
Shader "Voltaje/Humedo"
{
    Properties
    {
        _MainTex ("Sin uso", 2D) = "white" {} _Color ("Color", Color) = (.3,.03,.03,1) _Fat ("Grasa", Color) = (.7,.55,.35,1)
        _Mask ("Altura, vasos, grasa, sangre", 2D) = "gray" {} [Normal] _Nor ("Relieve", 2D) = "bump" {} _Scale ("Repeticiones por metro", Float) = 4
        _Wet ("Mojado", Range(0,1)) = .9 _Bump ("Fuerza del relieve", Range(0,2)) = 1 _Vein ("Vasos", Range(0,1)) = .7 _FatK ("Cantidad de grasa", Range(0,1)) = .5 _Blood ("Sangre", Range(0,1)) = .7 _Lump ("Bultos", Float) = .005 _Tube ("Tripa", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
        #pragma target 3.5
        sampler2D _Mask, _Nor; fixed4 _Color, _Fat; float _Scale, _Wet, _Bump, _Vein, _FatK, _Blood, _Lump, _Tube;
        struct Input { float3 p; float3 tn; float3 bn; float3 viewDir; };
        float3 lump (float3 q) { return (sin(q.yzx * 33 + q.zxy * 19) + sin(q.zxy * 71 + 2) * .45) * _Lump; }
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); float3 s = float3(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21), length(unity_ObjectToWorld._m02_m12_m22)); // el detalle no cambia de tamaño con el objeto
            float3 q = v.vertex.xyz * s, t = v.tangent.xyz, b = cross(v.normal, t) * v.tangent.w;
            if (_Tube > .5) { float a = v.texcoord.x * 6.2832; float3 n = float3(cos(a), 0, sin(a)); o.p = float3(n.x * .05, v.texcoord.y, n.z * .05); o.tn = float3(0, 1, 0); o.bn = cross(n, o.tn) * v.tangent.w; return; }
            const float e = .008; float3 l = lump(q), n2 = cross(t + (lump(q + t * e) - l) / e, b + (lump(q + b * e) - l) / e); n2 *= dot(n2, v.normal) < 0 ? -1 : 1;
            v.vertex.xyz += l / max(s, 1e-4); v.normal = normalize(n2); o.p = q; o.tn = t; o.bn = b;
        }
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            float3 p = i.p * _Scale, w0 = cross(i.tn, i.bn), w = abs(w0 / max(length(w0), 1e-4)) + 1e-3; w = pow(w, 4); w /= w.x + w.y + w.z;
            float4 m = tex2D(_Mask, p.zy) * w.x + tex2D(_Mask, p.xz + .37) * w.y + tex2D(_Mask, p.xy + .71) * w.z;
            float2 a = UnpackNormal(tex2D(_Nor, p.zy)).xy * w.x, b = UnpackNormal(tex2D(_Nor, p.xz + .37)).xy * w.y, c = UnpackNormal(tex2D(_Nor, p.xy + .71)).xy * w.z; float3 g = float3(b.x + c.x, a.y + c.y, a.x + b.y) * _Bump;
            float h = m.r, blood = smoothstep(.15, .85, m.a + (.5 - h) * .5) * _Blood; g *= 1 - blood * .45; o.Normal = normalize(float3(dot(g, i.tn), dot(g, i.bn), 1));
            float3 k = _Color.rgb * (.5 + h * .85); k = lerp(k, _Fat.rgb * (.45 + h * .75), m.b * _FatK); k = lerp(k, k * float3(.34, .13, .17), m.g * _Vein); k = lerp(k, float3(.105, .0035, .004) * (.6 + h * .7), blood * .92);
            float rim = pow(1 - saturate(dot(normalize(i.viewDir), o.Normal)), 3); o.Albedo = k; o.Emission = k * rim * float3(.22, .06, .05); o.Smoothness = lerp(_Wet * (.72 + h * .3), .94, blood * step(.3, _Wet)); o.Metallic = 0; o.Occlusion = saturate(.35 + h * .95);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
