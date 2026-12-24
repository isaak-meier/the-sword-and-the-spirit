Shader "SwordAndSpirit/Painted Sky"
{
    Properties { [NoScaleOffset] _MainTex ("Sky", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct Middle { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            Middle Vert(float4 position : POSITION, float2 uv : TEXCOORD0) { Middle o; o.clip = TransformObjectToHClip(position.xyz); o.uv = uv; return o; }
            float4 Frag(Middle i) : SV_Target { return float4(SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv, 0).rgb, 1.0); }
            ENDHLSL
        }
    }
}
