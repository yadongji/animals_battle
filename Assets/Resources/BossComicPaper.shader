Shader "ArenaAnimals/BossComicPaper"
{
    Properties
    {
        _BaseMap("Comic note",2D)="white"{} _BaseColor("Tint",Color)=(1,1,1,1)
        _FlashAmount("Flash",Range(0,1))=0 _FlashColor("Flash colour",Color)=(1,1,1,1)
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _BaseMap;float4 _BaseColor,_FlashColor;float _FlashAmount;
            struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;return o;}
            fixed4 frag(v2f i):SV_Target{fixed4 c=tex2D(_BaseMap,i.uv);clip(c.a-.01);c*=_BaseColor;c.rgb=lerp(c.rgb,_FlashColor.rgb,saturate(_FlashAmount));return c;}
            ENDCG
        }
    }
}
