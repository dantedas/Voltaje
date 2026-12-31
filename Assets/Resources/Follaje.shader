// Ramas y hojas recortadas que se mecen con el viento.
Shader "Voltaje/Follaje"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Rama", 2D) = "white" {}
        _Cutoff ("Recorte", Range(0,1)) = 0.4
        _Cull ("Caras ocultas", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull [_Cull]
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert alphatest:_Cutoff addshadow nolightmap nodynlightmap nodirlightmap exclude_path:deferred
        #pragma target 3.0
        sampler2D _MainTex; float4 _Color;
        struct Input { float2 uv_MainTex; float tone; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); o.tone = v.color.g;
            float3 w = mul(unity_ObjectToWorld, v.vertex).xyz; float t = _Time.y; float a = sin(t * 1.1 + w.x * 0.35 + w.z * 0.28) * 0.6 + sin(t * 2.7 + w.x * 1.3 + w.y * 1.7) * 0.4;
            w += float3(a, a * 0.35, sin(t * 1.4 + w.z * 0.4 + w.y) * 0.7) * v.color.r * 0.09; v.vertex.xyz = mul(unity_WorldToObject, float4(w, 1)).xyz;
        }
        void surf (Input IN, inout SurfaceOutput o) { float4 c = tex2D(_MainTex, IN.uv_MainTex); o.Albedo = c.rgb * _Color.rgb * 2 * IN.tone; o.Alpha = c.a; }
        ENDCG
    }
    FallBack "Legacy Shaders/Transparent/Cutout/VertexLit"
}
