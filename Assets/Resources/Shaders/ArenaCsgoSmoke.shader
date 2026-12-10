Shader "ArenaAnimals/CsgoVolumetricSmoke"
{
    Properties
    {
        _Color ("Smoke Tint", Color) = (0.86, 0.88, 0.90, 0.96)
        _ShadowColor ("Core Shadow", Color) = (0.36, 0.40, 0.46, 1)
        _BillowSpeed ("Billow Speed", Float) = 0.55
        _NoiseScale ("Noise Scale", Float) = 1.45
        _Softness ("Edge Softness", Range(0.5, 3.0)) = 1.45
        _Seed ("Cloud Seed", Float) = 0.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 200
        ZWrite Off
        Cull Back
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _ShadowColor;
            float _BillowSpeed;
            float _NoiseScale;
            float _Softness;
            float _Seed;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 objPos : TEXCOORD2;
            };

            float hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float noise3(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);

                float n000 = hash31(i + float3(0, 0, 0));
                float n100 = hash31(i + float3(1, 0, 0));
                float n010 = hash31(i + float3(0, 1, 0));
                float n110 = hash31(i + float3(1, 1, 0));
                float n001 = hash31(i + float3(0, 0, 1));
                float n101 = hash31(i + float3(1, 0, 1));
                float n011 = hash31(i + float3(0, 1, 1));
                float n111 = hash31(i + float3(1, 1, 1));

                float nx00 = lerp(n000, n100, f.x);
                float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x);
                float nx11 = lerp(n011, n111, f.x);

                float nxy0 = lerp(nx00, nx10, f.y);
                float nxy1 = lerp(nx01, nx11, f.y);
                return lerp(nxy0, nxy1, f.z);
            }

            float fbm3(float3 p)
            {
                float v = 0.0;
                float amp = 0.54;
                v += amp * noise3(p); p = p * 2.03 + float3(13.1, 7.7, 5.3); amp *= 0.5;
                v += amp * noise3(p); p = p * 2.07 + float3(3.7, 19.3, 11.9); amp *= 0.5;
                v += amp * noise3(p);
                return v;
            }

            v2f vert(appdata v)
            {
                v2f o;
                float t = _Time.y * _BillowSpeed + _Seed;
                // CS:GO-style rolling cauliflower surface puffs
                float w1 = sin(v.vertex.x * 5.2 + t * 2.1) * cos(v.vertex.z * 4.8 - t * 1.7);
                float w2 = sin(v.vertex.y * 6.0 - t * 2.5 + _Seed) * 0.65;
                float disp = (w1 + w2) * 0.095;
                float4 displaced = v.vertex + float4(v.normal * disp, 0.0);

                o.pos = UnityObjectToClipPos(displaced);
                o.worldPos = mul(unity_ObjectToWorld, displaced).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.objPos = displaced.xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 N = normalize(i.worldNormal);
                float3 V = normalize(_WorldSpaceCameraPos - i.worldPos);
                float ndotv = saturate(dot(N, V));

                // Swirling 3D volumetric FBM cloud density
                float t = _Time.y * _BillowSpeed;
                float3 sampleP = i.objPos * (_NoiseScale * 2.4) + float3(t * 0.55 + _Seed, -t * 0.35, t * 0.42 - _Seed * 0.7);
                float cloud = fbm3(sampleP);

                // Soft feathered silhouette with dense opaque CS:GO smoke interior
                float rim = pow(ndotv, _Softness);
                float density = saturate(rim * (0.72 + cloud * 0.85));
                float alpha = smoothstep(0.08, 0.58, density) * _Color.a;

                // Volumetric top-sun lighting + deep cool core self-shadowing
                float3 sunDir = normalize(float3(0.35, 0.85, -0.38));
                float hemi = saturate(dot(N, sunDir) * 0.5 + 0.5);
                float foldLight = saturate(hemi * 0.72 + cloud * 0.45 - (1.0 - ndotv) * 0.12);
                fixed3 rgb = lerp(_ShadowColor.rgb, _Color.rgb, smoothstep(0.18, 0.88, foldLight));

                return fixed4(rgb, alpha);
            }
            ENDCG
        }
    }
    FallBack "Transparent/Diffuse"
}
