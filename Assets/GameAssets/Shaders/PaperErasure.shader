Shader "ArenaAnimals/PaperErasure"
{
    Properties { _BaseMap("Paper",2D)="white"{} _BaseColor("Tint",Color)=(1,1,1,1) _Cutoff("Cutoff",Float)=.45 _FlashColor("Flash",Color)=(1,1,1,1) _FlashAmount("Flash amount",Float)=0 _EraseAmount("Erase",Float)=0 _LightingCeiling("Lighting ceiling",Float)=8 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _BaseMap;float4 _BaseMap_ST,_BaseColor,_FlashColor;float _Cutoff,_FlashAmount,_EraseAmount,_LightingCeiling;
            struct V { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 normal:TEXCOORD1; };
            V vert(appdata_base v){V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.texcoord,_BaseMap);o.normal=UnityObjectToWorldNormal(v.normal);return o;}
            fixed4 frag(V i,fixed facing:VFACE):SV_Target
            {fixed4 c=tex2D(_BaseMap,i.uv)*_BaseColor;clip(c.a-_Cutoff);float2 p=(i.uv-float2(.64,.49))/float2(.25,.24);float hole=1-smoothstep(.75,1,dot(p,p));float3 n=normalize(i.normal)*(facing>0?1:-1);float3 light=ShadeSH9(float4(n,1))+_LightColor0.rgb*saturate(dot(n,_WorldSpaceLightPos0.xyz));return fixed4(lerp(c.rgb*min(light,_LightingCeiling),_FlashColor.rgb,_FlashAmount),c.a*lerp(1,.16,hole*_EraseAmount));}
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            sampler2D _BaseMap;float4 _BaseMap_ST;float _Cutoff,_EraseAmount;
            struct V { V2F_SHADOW_CASTER;float2 uv:TEXCOORD1; };
            V vert(appdata_base v){V o;o.uv=TRANSFORM_TEX(v.texcoord,_BaseMap);TRANSFER_SHADOW_CASTER_NORMALOFFSET(o);return o;}
            float4 frag(V i):SV_Target{clip(tex2D(_BaseMap,i.uv).a-_Cutoff);float2 p=(i.uv-float2(.64,.49))/float2(.25,.24);clip(1-smoothstep(.75,1,dot(p,p))<.5||_EraseAmount<.5?1:-1);SHADOW_CASTER_FRAGMENT(i)}
            ENDCG
        }
    }
}
