Shader "BlockyTidy/Cedar"
{
    Properties { _Tint ("Tint (alpha: saturation)", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _Tint;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            float4 _Lamps[2]; // World position and squared range. Set by CabinLight.
            half _Flame;
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 local : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half2 light : TEXCOORD3; // Brightness of the face, and how much of it is direct sun.
                half4 color : COLOR;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.world=TransformObjectToWorld(v.position.xyz);
                o.position=TransformWorldToHClip(o.world);
                o.local=v.position.xyz-.01*v.normal; // Just inside the face, so grain cells do not flicker on their borders.
                float3 n=TransformObjectToWorldNormal(v.normal);
                o.normal=n;
                o.light.x=.68 + .36 * max(0,n.y) + .17 * max(0,-n.z) - .1 * max(0,n.x);
                o.light.y=saturate(3*dot(n,_MainLightPosition.xyz));
                o.color=v.color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                // Long grain runs along the boards, fine flecks (one per item voxel) on everything else.
                float3 p=floor(i.local*lerp(float3(15,15,15),float3(2,11,3),i.color.a));
                float3 q=frac(p*.1031);
                q+=dot(q,q.yzx+33.33);
                half fleck=frac((q.x+q.y)*q.z)-.5;
                // Skips the shadow map for the sky and for faces that turn away from the sun.
                half shade=i.light.y*(1-GetMainLightShadowFade(i.world));
                UNITY_BRANCH if(shade>0) shade*=1-MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
                half3 light=i.light.x*(1+fleck*lerp(.08,.14,i.color.a))*lerp(1,half3(.64,.6,.74),shade);
                for(int k=0;k<2;k++)
                {
                    float3 lamp=_Lamps[k].xyz-i.world;
                    float d=dot(lamp,lamp);
                    half near=saturate(1-d/max(_Lamps[k].w,1e-4));
                    light+=_Flame*near*near*(.45+.55*saturate(dot(i.normal,lamp)*rsqrt(d+1e-4)))*half3(.55,.34,.14);
                }
                half3 rgb=lerp(dot(i.color.rgb,half3(.3,.55,.15)),i.color.rgb,_Tint.a);
                rgb=saturate(rgb*light);
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb=SRGBToLinear(rgb);
                #endif
                return half4(rgb*_Tint.rgb,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float3 _LightDirection;
            float4 Vert(float4 position : POSITION,float3 normal : NORMAL) : SV_POSITION
            {
                float3 world=TransformObjectToWorld(position.xyz);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(world,TransformObjectToWorldNormal(normal),_LightDirection)));
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
