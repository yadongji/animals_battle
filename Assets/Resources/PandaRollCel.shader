Shader "ArenaAnimals/PandaRollCel"
{
    Properties
    {
        _MainTex("Graphic",2D)="white"{} _Color("Flat colour",Color)=(1,1,1,1)
        _Tint("Tint",Color)=(1,1,1,1) _FlashAmount("Flash",Range(0,1))=0 _FlashColor("Flash colour",Color)=(1,1,1,1)
        _Shade("Single hard shadow",Range(0,0.25))=.10
        [HideInInspector]_SrcBlend("Source",Float)=1 [HideInInspector]_DstBlend("Destination",Float)=0
        [HideInInspector]_ZWrite("Depth",Float)=1 [HideInInspector]_Cull("Faces",Float)=2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Blend [_SrcBlend] [_DstBlend] ZWrite [_ZWrite] Cull [_Cull]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;float4 _Color,_Tint,_FlashColor;float _FlashAmount,_Shade;
            struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 normal:TEXCOORD1;};
            v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;o.normal=UnityObjectToWorldNormal(v.normal);return o;}
            fixed4 frag(v2f i):SV_Target{fixed4 c=tex2D(_MainTex,i.uv)*_Color*_Tint;clip(c.a-.01);float hard=step(dot(normalize(i.normal),normalize(float3(-.4,.8,-.5))),-.1);c.rgb*=1-hard*_Shade;c.rgb=lerp(c.rgb,_FlashColor.rgb,saturate(_FlashAmount));return c;}
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct v2f{V2F_SHADOW_CASTER;};
            v2f vert(appdata_base v){v2f o;TRANSFER_SHADOW_CASTER_NORMALOFFSET(o);return o;}
            float4 frag(v2f i):SV_Target{SHADOW_CASTER_FRAGMENT(i)}
            ENDCG
        }
    }
}
