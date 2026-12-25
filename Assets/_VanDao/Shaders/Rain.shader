// Streaks that fall inside a box around the camera. All motion happens here, so rain costs the CPU nothing per drop.
// Vertex: position.xy = corner, uv = random start 0..1, uv2 = (speed, length). _Box = half size of the view. _Fall = seconds.
Shader "VanDao/Rain"
{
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
            float4 _Box, _Drift;
            float _Fall;
            struct Input { float3 position : POSITION; float2 start : TEXCOORD0; float2 shape : TEXCOORD1; };
            struct Varyings { float4 position : SV_POSITION; float fade : TEXCOORD0; };
            Varyings vert(Input i)
            {
                float2 size = 2 * _Box.xy + float2(2, 2);
                float2 q = i.start * size - _Drift.xy + float2(-0.12, -1) * i.shape.x * _Fall;
                q = frac(q / size) * size - size * 0.5;
                q += float2(0.12, 1) * (i.position.y * i.shape.y) + float2(i.position.x * 0.012, 0);
                Varyings o;
                o.position = TransformObjectToHClip(float3(q, 0));
                o.fade = 1 - i.position.y;
                return o;
            }
            float4 frag(Varyings i) : SV_Target { return float4(0.70, 0.80, 0.88, 0.30 * i.fade); }
            ENDHLSL
        }
    }
}
