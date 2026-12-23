Shader "SurvivalGame/NightFogOfWar2D"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _FogColor ("Fog Base Color", Color) = (0.14, 0.19, 0.27, 1)
        _FogAccentColor ("Fog Mist Accent", Color) = (0.24, 0.31, 0.41, 1)
        _FogOpacity ("Fog Opacity", Range(0, 1)) = 1
        _NoiseScale ("Mist Noise Scale", Float) = 0.48
        _NoiseSpeed ("Mist Drift Speed", Float) = 0.35
        _NoiseStrength ("Mist Contrast", Range(0, 1)) = 0.85
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 worldPos : TEXCOORD0;
            };

            fixed4 _FogColor;
            fixed4 _FogAccentColor;
            float _FogOpacity;
            float _NoiseScale;
            float _NoiseSpeed;
            float _NoiseStrength;
            int _RevealCount;
            float4 _RevealCircles[64]; // xy = tọa độ thế giới, z = bán kính nhìn rõ, w = bán kính mép sương

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                if (_FogOpacity <= 0.001)
                {
                    return fixed4(0, 0, 0, 0);
                }

                // Lấy độ rõ cao nhất trong tất cả vòng sáng (Player + Campfire/Torch đang cháy)
                float maxVisibility = 0.0;
                for (int idx = 0; idx < 64; idx++)
                {
                    if (idx >= _RevealCount) break;

                    float4 c = _RevealCircles[idx];
                    float dist = distance(i.worldPos, c.xy);
                    float vis = 1.0 - smoothstep(c.z, max(c.z + 0.05, c.w), dist);
                    maxVisibility = max(maxVisibility, vis);
                }

                // Tạo hiệu ứng làn sương mù cuộn trôi theo tọa độ thế giới
                float t = _Time.y * _NoiseSpeed;
                float2 p1 = i.worldPos * _NoiseScale + float2(t, t * 0.45);
                float2 p2 = i.worldPos * (_NoiseScale * 1.85) + float2(-t * 0.72, t * 0.58);
                float w1 = sin(p1.x) * cos(p1.y);
                float w2 = sin(p2.x + p2.y * 0.75) * cos(p2.y - p2.x * 0.65);
                float mist = saturate(0.5 + 0.30 * w1 + 0.20 * w2);

                fixed3 fogRgb = lerp(_FogColor.rgb, _FogAccentColor.rgb, mist * _NoiseStrength);
                float finalAlpha = saturate(_FogOpacity * (1.0 - maxVisibility));

                return fixed4(fogRgb, finalAlpha);
            }
            ENDCG
        }
    }
}