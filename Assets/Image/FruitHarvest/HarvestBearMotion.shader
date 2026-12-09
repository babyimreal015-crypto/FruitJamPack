Shader "FruitJam/UI/Harvest Bear Motion"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _BearMotion ("Blink, mouth, breath, lift", Vector) = (0, 1, 0, 0)
        [HideInInspector] _SpriteUV ("Sprite UV", Vector) = (0, 0, 1, 1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.5
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float2 localPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color, _TextureSampleAdd;
            float4 _ClipRect, _BearMotion, _SpriteUV;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.localPosition = v.vertex.xy;
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            // The mouth aperture changes height while its outer skin border stays in place.
            float2 MoveAperture(float2 uv, float2 center, float width, float2 margins, float aperture, float amount, float slope)
            {
                float x = abs(uv.x - center.x) / width;
                float y = uv.y - center.y + slope * (uv.x - center.x);
                float margin = y < 0.0 ? margins.x : margins.y;
                float scale = lerp(1.0, amount, 1.0 - smoothstep(.79, 1.0, x));
                float target = max(.003, aperture * scale);
                float offset = abs(y);
                float interior = offset * aperture / target;
                float skin = lerp(aperture, margin, saturate((offset - target) / (margin - target)));
                float source = offset < target ? interior : skin;
                uv.y += sign(y) * (source - offset) * step(offset, margin);
                return uv;
            }

            float SoftBand(float y, float center, float radius)
            {
                return 1.0 - smoothstep(.28, 1.0, abs(y - center) / radius);
            }

            float2 AnimateBear(float2 uv)
            {
                uv = MoveAperture(uv, float2(.481, .625), .105, float2(.045, .035), .027, _BearMotion.y, .07);

                // The shoulders breathe, while both paws and the basket move together.
                float chest = SoftBand(uv.y, .555, .116);
                uv.x -= (uv.x - .5) * .035 * _BearMotion.z * chest;
                uv.y -= .010 * _BearMotion.z * chest;

                float basket = SoftBand(uv.y, .356, .208);
                float paws = SoftBand(uv.y, .447, .116) * smoothstep(.23, .43, abs(uv.x - .5));
                uv.y -= (.017 * basket + .007 * paws) * _BearMotion.w;
                uv.x -= .014 * paws * _BearMotion.w * sign(.5 - uv.x);
                return uv;
            }

            fixed4 SampleBear(float2 uv, float2 dimensions)
            {
                return tex2D(_MainTex, _SpriteUV.xy + saturate(uv) * dimensions) + _TextureSampleAdd;
            }

            fixed3 BlinkEye(fixed3 face, float2 uv, float2 dimensions, float2 center, float2 radius, float blink)
            {
                float2 p = (uv - center) / radius;
                float ellipse = length(p);
                if (ellipse >= 1.1) return face;

                // Cover the eye with the color above the lid rather than pulling the muzzle upward.
                float seal = -.24 + .11 * p.x * p.x;
                float upper = lerp(1.2, seal, blink);
                float lower = lerp(-1.2, seal, blink);
                float cover = max(smoothstep(upper - .10, upper + .03, p.y),
                    1.0 - smoothstep(lower - .03, lower + .10, p.y));
                float boundary = 1.0 - smoothstep(.96, 1.1, ellipse);
                float2 lidUV = float2(uv.x, center.y + radius.y * (1.22 + .15 * saturate(p.y)));
                fixed3 lid = SampleBear(lidUV, dimensions).rgb;
                float closed = smoothstep(.72, .96, blink);
                float stroke = (1.0 - smoothstep(.045, .12, abs(p.y - seal))) *
                    (1.0 - smoothstep(.69, .91, abs(p.x))) * closed;
                return lerp(lerp(face, lid, max(cover, closed) * boundary), lid * .45, stroke);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 dimensions = max(_SpriteUV.zw - _SpriteUV.xy, .001);
                float2 originalUV = (i.texcoord - _SpriteUV.xy) / dimensions;
                float2 uv = AnimateBear(originalUV);
                fixed4 color = SampleBear(uv, dimensions);
                if (_BearMotion.x > .001)
                {
                    float blink = saturate(_BearMotion.x);
                    color.rgb = BlinkEye(color.rgb, originalUV, dimensions, float2(.388, .743), float2(.081, .048), blink);
                    color.rgb = BlinkEye(color.rgb, originalUV, dimensions, float2(.621, .707), float2(.080, .047), blink);
                }
                color *= i.color;
                color.a *= step(0.0, uv.x) * step(0.0, uv.y) * step(uv.x, 1.0) * step(uv.y, 1.0);
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.localPosition, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - .001);
                #endif
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
