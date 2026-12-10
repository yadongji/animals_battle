Shader "ArenaAnimals/ComedyStink"
{
 Properties{_Color("Cloud",Color)=(1,1,0.8,0.45)}
 SubShader{Tags{"Queue"="Transparent" "RenderType"="Transparent"} Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
 Pass{CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 fixed4 _Color;
 struct v{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 v vert(appdata_base a){v o;o.pos=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord;return o;}
 fixed4 frag(v i):SV_Target{fixed4 c=_Color;c.a*=pow(saturate(1-abs(i.uv.x*2-1)),.65)*sin(saturate(i.uv.y)*3.14159);return c;}
 ENDCG}
 }
}
