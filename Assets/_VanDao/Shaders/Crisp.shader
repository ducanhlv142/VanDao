// Enlarges a small picture so that every one of its dots has straight, even edges at any size: inside a dot nothing is blended,
// and only the last screen pixel between two dots is. The texture must be bilinear.
Shader "VanDao/Crisp"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            struct v2f { float4 position : SV_POSITION; float2 cell : TEXCOORD0; };
            v2f vert(appdata_base i)
            {
                v2f o;
                o.position = UnityObjectToClipPos(i.vertex);
                o.cell = i.texcoord.xy * _MainTex_TexelSize.zw;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 seam = floor(i.cell + 0.5);
                float2 at = seam + clamp((i.cell - seam) / max(fwidth(i.cell), 1e-5), -0.5, 0.5);
                return fixed4(tex2D(_MainTex, at * _MainTex_TexelSize.xy).rgb, 1);
            }
            ENDCG
        }
    }
}
