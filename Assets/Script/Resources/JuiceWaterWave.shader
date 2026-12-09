Shader "UI/JuiceWaterWave"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Fill ("Fill", Range(0,1)) = 1
        _WaveHeight ("Wave Height", Range(0,0.025)) = 0.006
        _WaveSpeed ("Wave Speed", Float) = 1.2
        _WaveCount ("Wave Count", Float) = 1.5
        _WaveTime ("Wave Time", Float) = 0
        _FullLevel ("Full Level", Range(0,1)) = 0.68
        _BottomLevel ("Bottom Level", Range(0,1)) = 0.015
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
            #pragma target 2.0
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
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 localPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _TextureSampleAdd;
            fixed4 _Color;
            float4 _ClipRect, _UVRect;
            float _Fill, _WaveHeight, _WaveSpeed, _WaveCount;
            float _WaveTime, _FullLevel, _BottomLevel;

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

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uvSize = max(_UVRect.zw - _UVRect.xy, float2(0.00001, 0.00001));
                float2 uv = (i.uv - _UVRect.xy) / uvSize;
                float fill = saturate(_Fill);
                float phase = uv.x * _WaveCount * 6.2831853;
                float t = _WaveTime * _WaveSpeed;
                float wave = (sin(phase + t) + 0.35 * sin(phase * 1.65 - t * 0.8)) / 1.35;
                float amplitude = _WaveHeight * smoothstep(0.0, 0.08, fill);
                float surface = lerp(_BottomLevel, _FullLevel, fill) + wave * amplitude;
                float edge = max(abs(_MainTex_TexelSize.y) / uvSize.y, 0.0001);
                float coverage = 1.0 - smoothstep(surface - edge, surface + edge, uv.y);
                coverage *= step(0.00001, fill);

                // Keep the original texture and silhouette completely stationary.
                fixed4 color = (tex2D(_MainTex, i.uv) + _TextureSampleAdd) * i.color;
                float rim = (1.0 - smoothstep(edge, edge * 3.0, surface - uv.y));
                color.rgb = lerp(color.rgb, fixed3(1, 0.94, 0.75), rim * 0.16);
                color.a *= coverage;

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
