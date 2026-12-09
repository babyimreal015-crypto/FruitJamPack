Shader "UI/PaperLabelRoll"
{
    Properties
    {
        [PerRendererData] _MainTex ("Label Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Progress ("Unroll Progress", Range(0,1)) = 0
        _RollWidth ("Roll Width", Range(0.05,0.45)) = 0.22
        _ShadowStrength ("Shadow Strength", Range(0,1)) = 0.25
        _PaperBackColor ("Paper Back Color", Color) = (1,0.95,0.82,1)
        _ContentRect ("Label Area", Vector) = (0.098,0.21,0.903,0.79)
        _UVRect ("Sprite UV Rect", Vector) = (0,0,1,1)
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
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 localPosition : TEXCOORD1;
                fixed4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color, _PaperBackColor, _TextureSampleAdd;
            float4 _UVRect, _ContentRect, _ClipRect;
            float _Progress, _RollWidth, _ShadowStrength;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.localPosition = v.vertex.xy;
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            // All shading and folding is confined to this label's own pixels.
            fixed4 PaperRollShape(float2 atlasUV)
            {
                float progress = saturate(_Progress);
                float2 uvSize = max(_UVRect.zw - _UVRect.xy, float2(0.00001, 0.00001));
                float2 uv = (atlasUV - _UVRect.xy) / uvSize;
                fixed4 original = tex2D(_MainTex, atlasUV) + _TextureSampleAdd;
                if (progress >= 0.9999) return original;

                float2 contentSize = max(_ContentRect.zw - _ContentRect.xy, float2(0.00001, 0.00001));
                float2 paperUV = (uv - _ContentRect.xy) / contentSize;
                float fold = 1.0 - progress;
                float width = max(0.00001, min(_RollWidth * sqrt(fold), fold));
                float edge = abs(_MainTex_TexelSize.x) / (uvSize.x * contentSize.x);

                // Right-hand side already lies flat on the jar.
                if (paperUV.x >= fold)
                {
                    float shadow = exp(-max(0.0, paperUV.x - fold) / 0.025);
                    shadow *= _ShadowStrength * saturate(width / 0.04);
                    original.rgb *= 1.0 - shadow;
                    return original;
                }

                float left = fold - width;
                if (paperUV.x < left || paperUV.y < 0.0 || paperUV.y > 1.0)
                    return fixed4(0,0,0,0);

                // Project a vertical paper cylinder onto the label rectangle.
                float s = saturate((paperUV.x - left) / width);
                float cylinderX = clamp(s * 2.0 - 1.0, -0.9999, 0.9999);
                float cylinderDepth = sqrt(max(0.0, 1.0 - cylinderX * cylinderX));
                float angle = acos(cylinderX);

                // UVs follow the cylinder's arc; the artwork visibly curls.
                float2 curvedPaperUV = paperUV;
                curvedPaperUV.x = saturate(fold - width * 0.5 * angle);
                float2 curvedUV = _ContentRect.xy + curvedPaperUV * contentSize;
                fixed4 front = tex2D(_MainTex, _UVRect.xy + curvedUV * uvSize) + _TextureSampleAdd;

                float light = 0.62 + 0.38 * cylinderDepth;
                fixed3 back = _PaperBackColor.rgb * light;
                float highlight = pow(saturate(1.0 - abs(s - 0.34) * 7.0), 3.0);
                back = lerp(back, fixed3(1,1,0.96), highlight * 0.34);
                float frontFacing = smoothstep(0.52, 0.94, s);
                fixed4 rolled;
                rolled.rgb = lerp(back, front.rgb * (0.65 + 0.35 * cylinderDepth), frontFacing);

                // Slightly rounded top and bottom ends make the roll legible.
                float cap = 0.022 * cylinderDepth * saturate(width / 0.06);
                float verticalEdge = max(abs(_MainTex_TexelSize.y) / (uvSize.y * contentSize.y), 0.0001);
                float verticalMask = smoothstep(cap, cap + verticalEdge, paperUV.y)
                    * (1.0 - smoothstep(1.0 - cap - verticalEdge, 1.0 - cap, paperUV.y));
                float sideMask = smoothstep(0.0, max(edge, 0.00001), paperUV.x - left);
                rolled.a = lerp(_PaperBackColor.a, front.a, frontFacing) * verticalMask * sideMask;

                // The visible top end shows wound paper layers, not a flat wipe.
                float capHeight = 0.045 * saturate(width / 0.06);
                float capY = (paperUV.y - (1.0 - capHeight)) / max(capHeight, 0.0001);
                float capRadius = sqrt(cylinderX * cylinderX + capY * capY);
                if (capRadius < 1.0 && capHeight > 0.001)
                {
                    float winding = (1.0 - smoothstep(0.025, 0.09, abs(capRadius - 0.77)))
                        + (1.0 - smoothstep(0.025, 0.09, abs(capRadius - 0.45)));
                    float core = 1.0 - smoothstep(0.08, 0.22, capRadius);
                    rolled.rgb = _PaperBackColor.rgb * (0.94 - winding * 0.23 - core * 0.45);
                    rolled.a = _PaperBackColor.a * (1.0 - smoothstep(0.94, 1.0, capRadius));
                }
                // As the last curl settles, respect the original rounded outline.
                // A rectangular paper back must not survive outside that outline.
                float settle = smoothstep(0.72, 0.90, progress);
                rolled.a *= lerp(1.0, saturate(original.a), settle);
                return rolled;
            }

            fixed4 PaperRoll(float2 atlasUV)
            {
                fixed4 original = tex2D(_MainTex, atlasUV) + _TextureSampleAdd;
                float finish = smoothstep(0.78, 0.96, saturate(_Progress));

                // Stop drawing subpixel cylinders and their narrow shadows.
                // The final state is exactly the original sprite, including alpha.
                if (_Progress >= 0.96) return original;

                fixed4 rolled = PaperRollShape(atlasUV);
                if (finish <= 0.0) return rolled;

                // Blend in premultiplied space so transparent corners do not
                // pick up a dark fringe during the final flattening.
                float alpha = lerp(rolled.a, original.a, finish);
                float3 premultiplied = lerp(rolled.rgb * rolled.a,
                    original.rgb * original.a, finish);
                return fixed4(premultiplied / max(alpha, 0.00001), alpha);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 color = PaperRoll(i.uv) * i.color;
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.localPosition, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
