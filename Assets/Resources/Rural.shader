// Casas, suelo, piedra y troncos de los mapas del asesino: textura con relieve orientada segun la cara.
Shader "Voltaje/Rural"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Textura", 2D) = "white" {}
        _Nor ("Relieve y huecos", 2D) = "bump" {}
        _Scale ("Repeticiones por metro", Float) = 0.5
        _Uv ("Usa las uv de la malla", Float) = 0
        _Grime ("Humedad junto al suelo", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard vertex:vert fullforwardshadows nolightmap nodynlightmap nodirlightmap exclude_path:deferred
        #pragma target 3.0
        sampler2D _MainTex, _Nor, _Detalle;
        float4 _Color; float _Scale, _Uv, _Grime;
        struct Input { float3 worldPos; float3 worldNormal; float2 muv; INTERNAL_DATA };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.muv = v.texcoord.xy; }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 N = normalize(WorldNormalVector(IN, float3(0,0,1))), T = WorldNormalVector(IN, float3(1,0,0)), B = WorldNormalVector(IN, float3(0,1,0)), p = IN.worldPos;
            float3 du, dv;
            if (abs(N.y) > 0.93) { du = float3(1,0,0); dv = float3(0,0,1); } else { du = normalize(float3(-N.z, 0, N.x)); dv = cross(N, du); dv *= dv.y < 0 ? -1.0 : 1.0; }
            float2 uv = _Uv > 0.5 ? IN.muv : float2(dot(p, du), dot(p, dv)) * _Scale;
            float4 c = tex2D(_MainTex, uv); float3 h = tex2D(_Nor, uv).xyz; float4 big = tex2D(_Detalle, uv / _Scale * 0.047 + 0.3);
            float3 col = _Color.rgb * c.rgb * 2.1 * lerp(0.74, 1.2, big.r);
            float low = _Grime * (abs(N.y) > 0.93 ? 0 : saturate(1 - p.y / (0.5 + big.g * 0.9))); col = lerp(col, col * float3(0.42, 0.43, 0.33), low * 0.8);
            o.Albedo = col * lerp(0.55, 1, h.z); o.Metallic = 0; o.Smoothness = c.a * (1 + low); o.Occlusion = h.z; o.Alpha = 1;
            float2 b = (h.xy * 2 - 1) * 1.5; float3 g = du * b.x + dv * b.y;
            o.Normal = normalize(float3(dot(g, T), dot(g, B), 1));
        }
        ENDCG
    }
    FallBack "Diffuse"
}
