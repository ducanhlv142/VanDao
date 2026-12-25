// The 2D lit look of a sprite on an ordinary mesh, for limbs, hair and cloth that bend.
// Same as Unity's Mesh2D-Lit-Default, but without depth writing and back face culling: parts lie in one plane, are layered by sorting order, and are mirrored.
Shader "VanDao/LimbLit"
{
    Properties
    {
        _MainTex ("Diffuse", 2D) = "white" {}
        _MaskTex ("Mask", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}
        [HideInInspector] _White ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex LitVertex
            #pragma fragment LitFragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            struct Attributes { COMMON_2D_INPUTS };
            struct Varyings { COMMON_2D_LIT_OUTPUTS };
            float4 _White;
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"
            Varyings LitVertex(Attributes input) { return CommonLitVertex(input); }
            half4 LitFragment(Varyings input) : SV_Target { return CommonLitFragment(input, _White); }
            ENDHLSL
        }
    }
}
