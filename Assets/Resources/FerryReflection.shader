Shader "Cinderport/Ferry Reflection"
{
    Properties
    {
        [PerRendererData] _MainTex ("Knight", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment reflection
            #pragma target 3.0
            #include "UnitySprites.cginc"
            float4 _MainTex_TexelSize;

            fixed4 reflection(v2f i) : SV_Target
            {
                // Quantize the refraction to the old knight's original pixel grid.
                float2 uv=i.texcoord;
                float row=floor(uv.y*_MainTex_TexelSize.w*.5);
                float crest=sin(row*.94+_Time.y*5);
                uv.x+=floor(crest*1.6+.5)*_MainTex_TexelSize.x;
                fixed4 sampleColor=SampleSpriteTexture(uv);
                float steel=saturate(.28+sampleColor.r+step(.84,crest)*.24);
                return fixed4(lerp(i.color.rgb*steel,1,smoothstep(.48,.9,sampleColor.b)),
                    sampleColor.a*i.color.a*(.86+.14*crest));
            }
            ENDCG
        }
    }
}
