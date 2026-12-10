Shader "ArenaAnimals/PandaGlassesGlint"
{
    Properties
    {
        _BaseMap("Intact sunglasses mask",2D)="white"{}
        _BaseColor("Glint",Color)=(1,1,1,1)
        _Sweep("Sweep",Float)=-.2
    }
    SubShader
    {
        Tags {"Queue"="Transparent+1" "RenderType"="Transparent"}
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _BaseMap;float4 _BaseColor;float _Sweep;
            struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;return o;}
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 mask=tex2D(_BaseMap,i.uv);
                float dark=1-smoothstep(.12,.32,max(mask.r,max(mask.g,mask.b)));
                float stripe=1-smoothstep(.012,.055,abs(i.uv.x+i.uv.y*.34-_Sweep));
                return fixed4(_BaseColor.rgb,_BaseColor.a*mask.a*dark*stripe);
            }
            ENDCG
        }
    }
}
