Shader "ArenaAnimals/PaperDust"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 position:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            v2f vert(appdata_full input) { v2f output;output.position=UnityObjectToClipPos(input.vertex);output.uv=input.texcoord.xy;output.color=input.color;return output; }
            fixed4 frag(v2f input):SV_Target { float2 p=input.uv-.5;return fixed4(input.color.rgb,input.color.a*saturate((.25-dot(p,p))*12)); }
            ENDCG
        }
    }
}
