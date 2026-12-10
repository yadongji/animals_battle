Shader "ArenaAnimals/PaperAfterimage"
{
    Properties
    {
        [MainTexture] _BaseMap("Captured cat part RGBA",2D)="white"{}
        [MainColor] _BaseColor("Fade tint",Color)=(1,1,1,.2)
        _Cutoff("Silhouette cutoff",Range(0,1))=.45
        _FlashColor("Flash",Color)=(1,1,1,1)
        _FlashAmount("Flash amount",Float)=0
    }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal": "[12.0,18.0)" }
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Name "AfterimageURP" Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor,_FlashColor;float _Cutoff,_FlashAmount;
            CBUFFER_END
            struct A{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};struct V{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
            V vert(A i){V o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.uv=i.uv;return o;}
            half4 frag(V i):SV_Target{half4 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);clip(c.a-_Cutoff);return half4(lerp(c.rgb*_BaseColor.rgb,_FlashColor.rgb,_FlashAmount),c.a*_BaseColor.a);}
            ENDHLSL
        }
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Name "AfterimageBuiltIn" Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _BaseMap;float4 _BaseColor,_FlashColor;float _Cutoff,_FlashAmount;
            struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            V vert(appdata_base i){V o;o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.texcoord;return o;}
            fixed4 frag(V i):SV_Target{fixed4 c=tex2D(_BaseMap,i.uv);clip(c.a-_Cutoff);return fixed4(lerp(c.rgb*_BaseColor.rgb,_FlashColor.rgb,_FlashAmount),c.a*_BaseColor.a);}
            ENDCG
        }
    }
    Fallback Off
}
