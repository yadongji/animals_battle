Shader "ArenaAnimals/ComicVfxPaper"
{
 Properties{_BaseMap("Comic ink",2D)="white"{} _BaseColor("Tint",Color)=(1,1,1,1) _FlashAmount("Flash",Range(0,1))=0 _FlashColor("Flash color",Color)=(1,1,1,1) _Cutoff("Cutoff",Float)=0}
 SubShader{Tags{"Queue"="Transparent" "RenderType"="Transparent"} Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
 Pass{CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _BaseMap;float4 _BaseColor,_FlashColor;float _FlashAmount;
 struct v{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 v vert(appdata_base a){v o;o.pos=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord;return o;}
 fixed4 frag(v i):SV_Target{fixed4 c=tex2D(_BaseMap,i.uv)*_BaseColor;c.rgb=lerp(c.rgb,_FlashColor.rgb,_FlashAmount);return c;}
 ENDCG}}
}
