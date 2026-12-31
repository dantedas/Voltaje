// Personajes con textura propia pintada sobre su plantilla.
Shader "Voltaje/Pintado"
{
    Properties
    {
        _MainTex ("Pintura", 2D) = "white" {}
        _Emit ("Emision", Color) = (0,0,0,0)
        _Soak ("Empapado", Range(0,1)) = 0
        _Chapa ("La transparencia marca el metal", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows nolightmap nodynlightmap nodirlightmap exclude_path:deferred
        #pragma target 3.0
        sampler2D _MainTex; half4 _Emit; half _Soak, _Chapa;
        struct Input { float2 uv_MainTex; float3 worldPos; };
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            half4 px = tex2D(_MainTex, IN.uv_MainTex); half3 c = px.rgb; half steel = _Chapa * (1 - px.a); float2 q = IN.uv_MainTex * 23; float n = 0.5 + 0.25 * sin(q.x + 2 * sin(q.y * 1.7)) + 0.25 * sin(q.y * 2.3 + 2 * sin(q.x));
            float b = smoothstep(1 - _Soak, 1.15 - _Soak * 0.9, n); o.Albedo = lerp(c, half3(0.2, 0.008, 0.012), b * 0.9); o.Smoothness = lerp(lerp(0.22, 0.62, steel), 0.8, b); o.Metallic = steel * 0.85 * (1 - b); o.Emission = _Emit.rgb;
        }
        ENDCG
    }
}
