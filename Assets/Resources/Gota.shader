// Sangre en el aire: la alumbra la luz del sitio, así que en lo oscuro no brilla.
Shader "Voltaje/Gota"
{
    Properties { _MainTex ("Gotas", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ VERTEXLIGHT_ON
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _MainTex; struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 light : TEXCOORD1; };
            v2f vert (appdata_full v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; float3 w = mul(unity_ObjectToWorld, v.vertex).xyz, l = ShadeSH9(float4(0, 1, 0, 1)) + _LightColor0.rgb * .35;
                #ifdef VERTEXLIGHT_ON
                l += Shade4PointLights(unity_4LightPosX0, unity_4LightPosY0, unity_4LightPosZ0, unity_LightColor[0].rgb, unity_LightColor[1].rgb, unity_LightColor[2].rgb, unity_LightColor[3].rgb, unity_4LightAtten0, w, float3(0, 1, 0)) * .6;
                #endif
                o.light = min(1.15, .3 + l); return o;
            }
            fixed4 frag (v2f i) : SV_Target { fixed4 c = tex2D(_MainTex, i.uv); return fixed4(c.rgb * i.light, c.a); }
            ENDCG
        }
    }
}
