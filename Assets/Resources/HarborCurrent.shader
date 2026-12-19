Shader "Cinderport/Surface Current"
{
    Properties
    {
        [PerRendererData] _MainTex ("Surface", 2D) = "white" {}
        _Flow ("Drift, pixel density, surface", Vector) = (3,0,16,0)
        _ActivityTime ("Activity clock", Float) = 0
        [PerRendererData] _WatchStorm ("Atoll storm", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Flow;
            float _ActivityTime, _WatchStorm;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 pixel : TEXCOORD1; float2 local : TEXCOORD2; };

            Varyings vert(float4 pos : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(pos);
                o.uv = uv;
                o.local = pos.xy;
                o.pixel = _Flow.z > 0 ? mul(unity_ObjectToWorld,pos).xy * _Flow.z : uv * float2(320,180);
                return o;
            }

            // Keep the original surface and its lighting. Only the moving crests,
            // reflected light and darker troughs contribute to this pass.
            float4 frag(Varyings i) : SV_Target
            {
                float mode = _Flow.w;
                float4 base = tex2D(_MainTex,i.uv);
                float3 c = base.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    c = LinearToGammaSpace(c);
                #endif
                float2 edge = abs(i.uv - .5);
                float mask = base.a;
                if (mode == 0) // Tiles. Reject bank pixels and clear corners.
                    mask *= step(.48,c.b-c.r) * step(.23,c.b-c.g);
                else if (mode == 1) // Town sea and canals
                    mask *= step(.085,c.g-c.r) * step(.204,c.b-c.r) * step(c.g-.04,c.b);
                else if (mode == 2) // River, including the shallows
                    mask *= step(.07,c.g-c.r) * step(.18,c.b-c.r);
                else if (mode == 3) // Pier or cavern. Exclude sky, planks and chamber floor.
                    mask *= step(i.uv.y,.796) * step(.13,c.b-c.g) * step(c.r,.115);
                else if (mode == 4 || mode == 5) // Shrine and causeway
                {
                    float outside = mode == 4 ? max(edge.x-.403,edge.y-.394) : edge.y-.342;
                    mask *= step(0,outside) * smoothstep(.07,.25,c.b-c.r) * step(c.g,c.b);
                }
                else if (mode == 6 || mode == 7) // Kiln channels and furnace streams
                {
                    float outside = mode == 6 ? max(edge.x-.422,edge.y-.365) : edge.y-.35;
                    mask *= step(0,outside) * smoothstep(.64,.95,c.r) * step(.16,c.g) * step(c.b,.22);
                }
                else if (mode == 9) // Fountain spray and basin. The sprite is a slice of the wharf atlas.
                    mask *= step(.19,c.b-c.r) * step(.12,c.g-c.r) * step(.37,i.local.y);
                else if (mode == 10)
                    mask *= step(i.uv.y,22.0/180.0);
                else if (mode == 11) // Island surf
                    mask *= step(0,max(edge.y-.34,edge.x-.395)) * step(.2,c.g-c.r) * step(.23,c.b-c.r);
                else if (mode == 12) // Moonvault water at the bottom of the stairs
                    mask *= step(i.uv.y,.15) * step(edge.x,.32) * step(.28,c.b-c.r);
                else if (mode == 13) // All pixels north of the quay are water.
                    mask *= max(step(88,(i.uv.y-.5)*496),step(.07,c.g-c.r)*step(.18,c.b-c.r));
                clip(mask-.015);

                float t = _Flow.z > 0 ? _Time.y : _ActivityTime;
                float2 p = floor(i.pixel);
                float2 v = _Flow.xy;
                bool hot = mode == 6 || mode == 7;
                if (mode == 6 && edge.x>.422) v = float2(0,-4);
                bool jet = mode == 9 && i.local.y>.48 && i.local.y<.77;
                if (jet) v=float2(0,-40);
                float2 q = p-v*t;
                if (mode == 13) // Last Watch Atoll
                {
                    // Long swells arrive from offshore. The short cross chop and
                    // the reflected current run at different speeds in the troughs.
                    float2 s = floor((i.uv-.5)*float2(784,496));
                    t += _ActivityTime;
                    float2 wave = s-v*t;
                    float roll = sin(wave.y*.24+wave.x*.038+1.68*sin(s.x*.046+t*.87));
                    float chop = sin(wave.y*.86+wave.x*.075+1.1*sin(s.x*.17-t*1.45));
                    float reflux = cos(s.y*1.63-t*2.16+s.x*.106+roll*2.1+sin(t-s.x*.14));
                    float h = roll*.45+chop*.35+reflux*.2;
                    float glint = smoothstep(.47,.91,h);
                    float dark = smoothstep(.27,.82,-h);
                    float depth = s.y-88; // north lip at 5.5 units, 16 pixels/unit
                    float shore = step(0,depth)*(1-smoothstep(149,169,abs(s.x)));
                    float lap = 5.6+roll*2.5+sin(s.x*.09+1.25*t)*1.4+3.3*sin(t*2.23+s.x*.039);
                    float foam = (1-smoothstep(0,2.8,abs(depth-lap+chop)))*shore
                        *smoothstep(-.62,.34,reflux+roll*.46);
                    float light = glint*.33+foam*.73;
                    float3 tint = lerp(float3(.006,.027,.114),float3(.16,.74,.83),step(0,h));
                    tint = lerp(tint,float3(.77,1,.93),saturate(foam+glint*glint));
                    // Wrap the shallows around the two corners of the 19-unit
                    // pier. The baked colour change would otherwise end squarely.
                    float2 corner = float2(abs(s.x)-152,depth);
                    float r = length(corner);
                    float blend = smoothstep(-7,23,corner.x)*(1-smoothstep(34,76,r));
                    float shallows = 1-smoothstep(5,52,r+roll*6+chop*2);
                    float3 bed = lerp(float3(.009,.048,.16),float3(.016,.24,.327),shallows);
                    float shine = saturate(light+dark*.27+.04*abs(h));
                    float opacity = shine+blend*(1-shine);
                    tint = lerp(bed,tint,shine/max(.001,opacity));
                    // During the last toll the deep water darkens first. Keep
                    // the white shore reflection, paving and warnings legible.
                    float storm = _WatchStorm*smoothstep(-18,48,depth);
                    float trough = storm*(1-.83*glint)*(1-foam);
                    float coverage = .68*trough;
                    float3 indigo = lerp(float3(.003,.009,.065),float3(.018,.067,.235),.5+.5*roll);
                    float over = coverage+opacity*(1-coverage);
                    tint = lerp(tint,indigo,coverage/max(.001,over));
                    opacity = over;
                    #ifdef UNITY_COLORSPACE_GAMMA
                        tint = LinearToGammaSpace(tint);
                    #endif
                    return float4(tint,mask*opacity);
                }
                // Shear the two travelling wave fronts so the bands meet and split.
                float a = sin(q.x*.32 + q.y*.76 + 1.45*sin(q.x*.14-q.y*.17+t*.36));
                float b = sin(q.y*1.52 - q.x*.18 + 1.25*sin(q.x*.29+q.y*.13-t*.63));
                float swell = sin(q.y*.48 + q.x*.075 + 1.7*cos(q.x*.11+t*.45));
                float h = .46*a + .29*b + .25*swell;
                float glint = smoothstep(.55,.87,h);
                float shadow = smoothstep(.35,.84,-h);
                float strength = jet ? .78 : hot ? .44 : mode == 0 ? .24 : .30;
                float3 crest = hot ? float3(1,.79,.13) : float3(.34,.9,.96);
                float3 deep = hot ? float3(.61,.033,.006) : float3(.008,.04,.11);
                float3 tint = h>0 ? crest : deep;
                if (jet) tint = h>0 ? float3(.93,1,1) : float3(.025,.36,.72);
                #ifdef UNITY_COLORSPACE_GAMMA
                    tint = LinearToGammaSpace(tint);
                #endif
                return float4(tint,mask*strength*(glint + shadow*.64 + .19*abs(h)));
            }
            ENDCG
        }
    }
}
