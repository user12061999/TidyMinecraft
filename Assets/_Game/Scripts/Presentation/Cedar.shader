Shader "BlockyTidy/Cedar"
{
    Properties { _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            CBUFFER_END
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct Varyings { float4 position : SV_POSITION; float3 local : TEXCOORD0; half4 color : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.position=TransformObjectToHClip(v.position.xyz);
                o.local=v.position.xyz;
                float3 n=TransformObjectToWorldNormal(v.normal);
                half light = .68 + .36 * max(0,n.y) + .17 * max(0,-n.z) - .1 * max(0,n.x);
                o.color=half4(v.color.rgb*light,v.color.a);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                // Coarse grain runs along the boards, fine flecks on the collectibles.
                float3 p=floor(i.local*lerp(float3(12,12,12),float3(2,11,3),i.color.a));
                float3 q=frac(p*.1031);
                q+=dot(q,q.yzx+33.33);
                half fleck=frac((q.x+q.y)*q.z)-.5;
                half3 rgb=saturate(i.color.rgb*(1+fleck*lerp(.08,.17,i.color.a)));
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb=SRGBToLinear(rgb);
                #endif
                return half4(rgb*_Tint.rgb,1);
            }
            ENDHLSL
        }
    }
}
