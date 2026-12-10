Shader "ArenaAnimals/PaperStandee"
{
    Properties
    {
        [MainTexture] _BaseMap("Paper PNG (RGBA)", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _BushVisibility("Bush visibility",Range(0,1))=1
        _Cutoff("Alpha Cutoff", Range(0,1)) = 0.45
        _FlashColor("Hit Flash Color", Color) = (1,1,1,1)
        _FlashAmount("Hit Flash", Range(0,1)) = 0
        _LightingCeiling("Lighting ceiling (8 preserves legacy)",Float)=8
    }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal": "[12.0,18.0)" }
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off ZWrite On
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor, _FlashColor;
            float _Cutoff, _FlashAmount,_LightingCeiling,_BushVisibility;
        CBUFFER_END
        struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
        struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 positionWS:TEXCOORD1; half3 normalWS:TEXCOORD2; };
        Varyings PaperVert(Attributes input)
        {
            Varyings output;
            output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            return output;
        }
        half4 PaperSample(float2 uv)
        {
            half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
            clip(color.a - _Cutoff); clip(_BushVisibility-frac(sin(dot(floor(uv*256),float2(12.9898,78.233)))*43758.5453)); return color;
        }
        ENDHLSL
        Pass
        {
            Name "PaperLit" Tags { "LightMode"="UniversalForwardOnly" }
            Stencil { Ref 1 ReadMask 1 WriteMask 1 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex PaperVert
            #pragma fragment PaperLit
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            half4 PaperLit(Varyings input, bool front:SV_IsFrontFace):SV_Target
            {
                half4 baseColor = PaperSample(input.uv);
                half3 normal = normalize(input.normalWS) * (front ? 1 : -1);
                Light main = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 light = SampleSH(normal) + main.color * saturate(dot(normal, main.direction)) * main.shadowAttenuation * main.distanceAttenuation;
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint i = 0; i < count; i++)
                {
                    Light extra = GetAdditionalLight(i, input.positionWS);
                    light += extra.color * saturate(dot(normal, extra.direction)) * extra.distanceAttenuation * extra.shadowAttenuation;
                }
                #endif
                return half4(lerp(baseColor.rgb * min(light,_LightingCeiling), _FlashColor.rgb, _FlashAmount), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex PaperShadowVert
            #pragma fragment PaperDepth
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection, _LightPosition;
            Varyings PaperShadowVert(Attributes input)
            {
                Varyings output = PaperVert(input);
                float3 lightDirection = _LightDirection;
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                lightDirection = normalize(_LightPosition - output.positionWS);
                #endif
                float3 normal = output.normalWS * (dot(output.normalWS, lightDirection) < 0 ? -1 : 1);
                output.positionCS = TransformWorldToHClip(ApplyShadowBias(output.positionWS, normal, lightDirection));
                #if UNITY_REVERSED_Z
                output.positionCS.z = min(output.positionCS.z, UNITY_NEAR_CLIP_VALUE * output.positionCS.w);
                #else
                output.positionCS.z = max(output.positionCS.z, UNITY_NEAR_CLIP_VALUE * output.positionCS.w);
                #endif
                return output;
            }
            half4 PaperDepth(Varyings input):SV_Target { PaperSample(input.uv); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex PaperVert
            #pragma fragment PaperDepth
            half4 PaperDepth(Varyings input):SV_Target { PaperSample(input.uv); return 0; }
            ENDHLSL
        }
    }
    // Existing project uses Built-in. The same RGBA cutout and two-sided shadow contract applies here.
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off ZWrite On
        Pass
        {
            Name "PaperLitBuiltIn" Tags { "LightMode"="ForwardBase" }
            Stencil { Ref 1 ReadMask 1 WriteMask 1 Comp Always Pass Replace }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            sampler2D _BaseMap; float4 _BaseMap_ST; fixed4 _BaseColor, _FlashColor; float _Cutoff, _FlashAmount, _LightingCeiling,_BushVisibility;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float3 normal:TEXCOORD2; SHADOW_COORDS(3) };
            v2f vert(appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz; o.normal = UnityObjectToWorldNormal(v.normal);
                TRANSFER_SHADOW(o); return o;
            }
            fixed4 frag(v2f i, fixed facing:VFACE):SV_Target
            {
                fixed4 color = tex2D(_BaseMap, i.uv) * _BaseColor; clip(color.a - _Cutoff); clip(_BushVisibility-frac(sin(dot(floor(i.uv*256),float2(12.9898,78.233)))*43758.5453));
                float3 n = normalize(i.normal) * (facing >= 0 ? 1 : -1);
                UNITY_LIGHT_ATTENUATION(shadow, i, i.world);
                float3 lighting = ShadeSH9(float4(n,1)) + _LightColor0.rgb * saturate(dot(n, normalize(UnityWorldSpaceLightDir(i.world)))) * shadow;
                return fixed4(lerp(color.rgb * min(lighting,_LightingCeiling), _FlashColor.rgb, _FlashAmount),1);
            }
            ENDCG
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            sampler2D _BaseMap; float4 _BaseMap_ST; fixed4 _BaseColor; float _Cutoff,_BushVisibility;
            struct v2f { V2F_SHADOW_CASTER; float2 uv:TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; o.uv = TRANSFORM_TEX(v.texcoord, _BaseMap); TRANSFER_SHADOW_CASTER_NORMALOFFSET(o); return o; }
            float4 frag(v2f i):SV_Target { clip(tex2D(_BaseMap,i.uv).a * _BaseColor.a - _Cutoff); clip(_BushVisibility-frac(sin(dot(floor(i.uv*256),float2(12.9898,78.233)))*43758.5453)); SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback Off
}
