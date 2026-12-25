Shader "BlockyTidy/Soft"
{
    // Soft shade and glow. Vertex colours are linear and premultiplied: rgb adds light, alpha hides what is behind.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half _Flame;
            struct Attributes { float4 position : POSITION; half4 color : COLOR; };
            struct Varyings { float4 position : SV_POSITION; half4 color : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.position=TransformObjectToHClip(v.position.xyz);
                o.color=half4(v.color.rgb*_Flame,v.color.a);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return i.color; }
            ENDHLSL
        }
    }
}
