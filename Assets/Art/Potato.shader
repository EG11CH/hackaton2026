Shader "Nadya/Potato"
{
    SubShader
    {
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Vertex { float4 position : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct Output { float4 position : SV_POSITION; float3 normal : TEXCOORD0; float4 color : COLOR; };
            Output vert(Vertex v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.position);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float light = 0.62 + 0.43 * saturate(dot(n, normalize(float3(-0.45,0.65,-0.75))));
                float3 rgb = i.color.rgb * light * smoothstep(-0.22,0.16,-n.z);
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb = GammaToLinearSpace(rgb);
                #endif
                return fixed4(rgb,1);
            }
            ENDCG
        }
    }
}
