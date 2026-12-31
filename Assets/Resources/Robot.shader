// Chapa, acero, goma y pelaje de los robots: textura con relieve pegada a cada pieza por tres ejes.
Shader "Voltaje/Robot"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Textura y brillo", 2D) = "white" {}
        _Nor ("Relieve, huecos y metal", 2D) = "bump" {}
        _Scale ("Repeticiones por metro", Float) = 1
        _Metal ("Metal", Float) = 1
        _Tint ("El metal toma el color", Float) = 0
        _Emit ("Emision", Color) = (0,0,0,0)
        _Soak ("Empapado", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard vertex:vert fullforwardshadows nolightmap nodynlightmap nodirlightmap exclude_path:deferred
        #pragma target 3.0
        sampler2D _MainTex, _Nor, _Detalle; float4 _Color; half4 _Emit; float _Scale; half _Metal, _Tint, _Soak;
        struct Input { float3 op; float3 on; float3 worldNormal; INTERNAL_DATA };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.op = v.vertex.xyz; o.on = v.normal; }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 n = normalize(IN.on), w = pow(abs(n), 5); w /= w.x + w.y + w.z; float3 p = IN.op * _Scale;
            float2 ux = p.zy + 0.31, uy = p.xz, uz = p.xy + 0.67;
            half4 c = tex2D(_MainTex, ux) * w.x + tex2D(_MainTex, uy) * w.y + tex2D(_MainTex, uz) * w.z;
            half4 hx = tex2D(_Nor, ux), hy = tex2D(_Nor, uy), hz = tex2D(_Nor, uz), h = hx * w.x + hy * w.y + hz * w.z;
            float3 g = float3(0, hx.y * 2 - 1, hx.x * 2 - 1) * w.x + float3(hy.x * 2 - 1, 0, hy.y * 2 - 1) * w.y + float3(hz.x * 2 - 1, hz.y * 2 - 1, 0) * w.z;
            half big = tex2D(_Detalle, IN.op.xy * 0.9 + IN.op.z * 0.7).r, metal = h.a * _Metal;
            half3 col = c.rgb * 2.05 * lerp(_Color.rgb, 1, h.a * (1 - _Tint) * 0.75) * lerp(0.6, 1.18, big);
            half gl = dot(col, half3(0.3, 0.55, 0.15)); half rub = 1 - h.a; col = lerp(gl.xxx, col, lerp(0.85, 0.62, rub)) * lerp(0.86, 0.74, rub); // colores comidos por los años
            half g1 = tex2D(_Detalle, IN.op.zy * 0.55 + IN.op.x * 0.4 + 0.3).r, g2 = tex2D(_Detalle, float2(IN.op.x * 2.6 + IN.op.z * 2.1, IN.op.y * 0.35)).r; half grime = saturate(smoothstep(0.44, 0.66, g1) * 0.65 + smoothstep(0.52, 0.72, g2) * 0.55 + (1 - h.b) * 0.35);
            col = lerp(col, col * half3(0.26, 0.2, 0.13) + half3(0.006, 0.005, 0.003), grime * 0.82); c.a *= 1 - grime * 0.35;
            half b = smoothstep(1 - _Soak, 1.15 - _Soak * 0.9, big * 0.7 + (1 - h.b) * 0.3);
            o.Albedo = lerp(col * lerp(0.4, 1, h.b), half3(0.17, 0.007, 0.01), b * 0.9); o.Metallic = metal * 0.9 * (1 - b); o.Smoothness = lerp(c.a, 0.82, b); o.Occlusion = h.b; o.Emission = _Emit.rgb; o.Alpha = 1;
            g = mul((float3x3)unity_ObjectToWorld, g) * 1.5; float3 T = WorldNormalVector(IN, float3(1,0,0)), B = WorldNormalVector(IN, float3(0,1,0));
            o.Normal = normalize(float3(dot(g, T), dot(g, B), 1));
        }
        ENDCG
    }
    FallBack "Diffuse"
}