Shader "ArenaAnimals/PaperStainStencil"
{
    Properties
    {
        [MainTexture] _BaseMap("Ink RGBA",2D)="white"{}
        [MainColor] _BaseColor("Ink tint",Color)=(1,0,0,1)
        _SilhouetteMap("Owner part alpha",2D)="white"{}
        _OwnerCutoff("Owner alpha cutoff",Range(0,1))=.45
        _StainParams("Rotation, scale, offset",Vector)=(0,1,0,0)
        _FlashColor("Hit flash",Color)=(1,1,1,1)
        _FlashAmount("Hit flash amount",Float)=0
        _FaceSide("Cached front/back side (0 = both)",Float)=0
        _Cutoff("Ink cutoff",Float)=.01
    }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal": "[12.0,18.0)" }
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest LEqual Offset -1,-1 Blend SrcAlpha OneMinusSrcAlpha
        Stencil { Ref 1 ReadMask 1 Comp Equal Pass Keep }
        Pass
        {
            Name "StainURP" Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_SilhouetteMap);SAMPLER(sampler_SilhouetteMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST,_BaseColor,_StainParams,_FlashColor;float _OwnerCutoff,_FlashAmount,_Cutoff,_FaceSide;
            CBUFFER_END
            struct A{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};struct V{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
            V vert(A v){V o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;return o;}
            half4 frag(V i,bool front:SV_IsFrontFace):SV_Target
            {
                clip((front?1:-1)*_FaceSide+.01);
                // Ref 1 is shared by all animals. This owner-part gate also prevents borrowing another animal's stencil.
                clip(SAMPLE_TEXTURE2D(_SilhouetteMap,sampler_SilhouetteMap,i.uv).a-_OwnerCutoff);
                float2 p=(i.uv-.5)*_StainParams.y;float s=sin(_StainParams.x),c=cos(_StainParams.x);
                float2 uv=float2(c*p.x-s*p.y,s*p.x+c*p.y)+.5+_StainParams.zw;
                clip(min(min(uv.x,uv.y),min(1-uv.x,1-uv.y)));
                half4 ink=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv)*_BaseColor;clip(ink.a-_Cutoff);
                return half4(lerp(ink.rgb,_FlashColor.rgb,_FlashAmount),ink.a);
            }
            ENDHLSL
        }
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest LEqual Offset -1,-1 Blend SrcAlpha OneMinusSrcAlpha
        Stencil { Ref 1 ReadMask 1 Comp Equal Pass Keep }
        Pass
        {
            Name "StainBuiltIn" Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _BaseMap,_SilhouetteMap;float4 _BaseColor,_StainParams,_FlashColor;float _OwnerCutoff,_FlashAmount,_Cutoff,_FaceSide;
            struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            V vert(appdata_base v){V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;return o;}
            fixed4 frag(V i,fixed facing:VFACE):SV_Target
            {
                clip((facing>=0?1:-1)*_FaceSide+.01);
                clip(tex2D(_SilhouetteMap,i.uv).a-_OwnerCutoff);
                float2 p=(i.uv-.5)*_StainParams.y;float s=sin(_StainParams.x),c=cos(_StainParams.x);
                float2 uv=float2(c*p.x-s*p.y,s*p.x+c*p.y)+.5+_StainParams.zw;
                clip(min(min(uv.x,uv.y),min(1-uv.x,1-uv.y)));
                fixed4 ink=tex2D(_BaseMap,uv)*_BaseColor;clip(ink.a-_Cutoff);
                return fixed4(lerp(ink.rgb,_FlashColor.rgb,_FlashAmount),ink.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
