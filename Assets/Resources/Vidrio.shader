Shader "Voltaje/Vidrio" {
  SubShader {
    Tags { "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
      Blend One OneMinusSrcAlpha ZWrite Off Cull Back
      CGPROGRAM
      #pragma vertex v
      #pragma fragment f
      #pragma multi_compile_fog
      #include "UnityCG.cginc"
      struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; UNITY_FOG_COORDS(2) };
      V v(appdata_base i) { V o; o.pos = UnityObjectToClipPos(i.vertex); o.w = mul(unity_ObjectToWorld, i.vertex).xyz; o.n = UnityObjectToWorldNormal(i.normal); UNITY_TRANSFER_FOG(o, o.pos); return o; }
      fixed4 f(V i) : SV_Target {
        float3 n = normalize(i.n), eye = normalize(_WorldSpaceCameraPos - i.w), r = reflect(-eye, n);
        float fres = .07 + .93 * pow(1 - saturate(dot(eye, n)), 4);
        float4 e = UNITY_SAMPLE_TEXCUBE(unity_SpecCube0, r);
        float3 sky = DecodeHDR(e, unity_SpecCube0_HDR);
        float shine = pow(saturate(1 - abs(frac((i.w.x + i.w.z) * .35 + i.w.y * .5 - eye.x) - .5) * 9), 2) * .18;
        float3 c = float3(.02,.07,.08) + sky * (fres * .9 + .1) + shine;
        fixed4 col = fixed4(c, saturate(.16 + fres * .6));
        UNITY_APPLY_FOG(i.fogCoord, col); return col;
      }
      ENDCG
    }
  }
}