// ---------------------------------------------------------------------------
//  Atagi · шейдер миникарты.
//  Рисует круглую «рисованную» рамку прямо из UV: маска круга + двойное кольцо
//  + внутреннее затемнение по краю + лёгкая стилизация цвета (тёплая бумага).
//  Ни одного импортированного ассета — рамка не «пикселит» на любом разрешении.
//  Работает и в Built-in, и в URP (это UI-шейдер, он не зависит от пайплайна).
// ---------------------------------------------------------------------------
Shader "Atagi/UI/MinimapMask"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Radius ("Radius (0..0.5)", Range(0.05, 0.5)) = 0.47
        _Softness ("Edge softness", Range(0.001, 0.05)) = 0.006
        _RingWidth ("Ring width", Range(0.0, 0.08)) = 0.018
        _RingColor ("Ring color", Color) = (0.945, 0.847, 0.596, 1)
        _RingColor2 ("Inner ring color", Color) = (0.184, 0.325, 0.435, 1)
        _Vignette ("Inner shadow", Range(0, 1)) = 0.55
        _Saturation ("Saturation", Range(0, 2)) = 1.12
        _Tint ("Warm tint", Color) = (0.98, 0.99, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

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
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _RingColor;
            fixed4 _RingColor2;
            fixed4 _Tint;
            float _Radius;
            float _Softness;
            float _RingWidth;
            float _Vignette;
            float _Saturation;

            v2f vert (appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 centered = i.texcoord - 0.5;
                float dist = length(centered);

                float innerEdge = _Radius - _RingWidth;

                // Маска самого «полотна» карты (внутри кольца, с мягким краем).
                float body = 1.0 - smoothstep(innerEdge - _Softness, innerEdge + _Softness, dist);

                // Внешний контур кольца.
                float outer = 1.0 - smoothstep(_Radius - _Softness, _Radius + _Softness, dist);
                float ring = saturate(outer - body);

                fixed4 map = tex2D(_MainTex, i.texcoord) * i.color;

                // Стилизация под «рисованную» карту: чуть больше насыщенности + тёплый тон.
                float luminance = dot(map.rgb, float3(0.299, 0.587, 0.114));
                map.rgb = lerp(luminance.xxx, map.rgb, _Saturation) * _Tint.rgb;

                // Внутреннее затемнение к краю — объём у рамки.
                float edgeFactor = saturate(dist / max(innerEdge, 0.0001));
                float vignette = lerp(1.0 - _Vignette, 1.0, smoothstep(0.55, 1.0, edgeFactor));
                map.rgb *= vignette;

                // Двойное кольцо: золотая внешняя часть + холодная тёмная внутренняя кромка.
                float ringPos = saturate((dist - innerEdge) / max(_RingWidth, 0.0001)); // 0 — внутри, 1 — снаружи
                map.rgb = lerp(map.rgb, _RingColor.rgb, ring);
                map.rgb = lerp(map.rgb, _RingColor2.rgb, ring * (1.0 - smoothstep(0.0, 0.45, ringPos)));

                // Снежный блик на верхней кромке кольца.
                float topHighlight = smoothstep(0.0, 1.0, saturate(centered.y * 3.0)) * ring;
                map.rgb += topHighlight * 0.16;

                map.a = max(body, ring * _RingColor.a) * i.color.a;
                map.a = saturate(map.a);

                clip(map.a - 0.001);
                return map;
            }
            ENDCG
        }
    }

    Fallback "UI/Default"
}
