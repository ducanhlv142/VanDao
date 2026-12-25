// Vertex colour times texture, never lit. Used for danger signals, blade trails, rain and the white hit flash.
// Has no per-material constant buffer on purpose: that keeps SpriteRenderer flipping on the CPU, so flipX works here too.
Shader "VanDao/Flat"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Flash ("Flash to white", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float _Flash;
            struct Input { float3 position : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            Varyings vert(Input i)
            {
                Varyings o;
                o.position = TransformObjectToHClip(i.position);
                o.color = i.color;
                o.uv = i.uv;
                return o;
            }
            float4 frag(Varyings i) : SV_Target
            {
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;
                c.rgb = lerp(c.rgb, float3(1, 0.96, 0.9), _Flash);
                return c;
            }
            ENDHLSL
        }
    }
}
