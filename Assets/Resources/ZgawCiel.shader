// Zgaw - le ciel du jeu (degrade, soleil ou lune, nuages fins, etoiles la nuit)
// A mettre dans Assets/Resources. Les couleurs sont reglees par le script GraphismesHD.
Shader "Zgaw/Ciel"
{
    Properties
    {
        _Zenith ("Haut du ciel", Color) = (0.20, 0.16, 0.46, 1)
        _Milieu ("Milieu du ciel", Color) = (0.47, 0.34, 0.72, 1)
        _Horizon ("Horizon", Color) = (1.00, 0.58, 0.66, 1)
        _Sol ("Sous l'horizon", Color) = (0.78, 0.62, 0.62, 1)
        _CouleurSoleil ("Soleil", Color) = (1.00, 0.62, 0.38, 1)
        _CouleurNuages ("Nuages", Color) = (0.96, 0.62, 0.78, 1)
        _DirSoleil ("Direction du soleil", Vector) = (0, 0.1, 1, 0)
        _Nuages ("Quantite de nuages", Range(0, 1)) = 0.65
        _Exposition ("Exposition", Range(0, 3)) = 1
        _Etoiles ("Etoiles (nuit)", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _Zenith, _Milieu, _Horizon, _Sol, _CouleurSoleil, _CouleurNuages;
            float4 _DirSoleil;
            float _Nuages, _Exposition, _Etoiles;

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float hash21 (float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float bruit (float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm (float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int k = 0; k < 5; k++)
                {
                    v += a * bruit(p);
                    p = p * 2.03 + float2(17.1, 9.2);
                    a *= 0.5;
                }
                return v;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 s = normalize(_DirSoleil.xyz);
                float y = d.y;
                float h = saturate(y);

                // Degrade : horizon -> milieu -> zenith
                float t1 = smoothstep(0.0, 0.30, h);
                float t2 = smoothstep(0.18, 0.95, h);
                float3 col = lerp(_Horizon.rgb, _Milieu.rgb, t1);
                col = lerp(col, _Zenith.rgb, t2);

                // Lueur autour du soleil (plus forte pres de l'horizon)
                float cosA = dot(d, s);
                float lueur = pow(saturate(cosA * 0.5 + 0.5), 8.0) * (1.0 - 0.6 * t1);
                col += _CouleurSoleil.rgb * lueur * 0.25;
                col += _CouleurSoleil.rgb * pow(saturate(cosA), 90.0) * 0.7;

                // Nuages fins et etires (cirrus), eclaires du cote du soleil
                if (_Nuages > 0.001 && y > 0.0)
                {
                    float2 uv = d.xz / (y + 0.08);
                    uv = float2(uv.x * 0.45 + uv.y * 0.15, uv.y * 1.6);
                    uv += _Time.x * float2(0.15, 0.04);
                    float n = fbm(uv * 1.3);
                    float nuage = smoothstep(0.52, 0.80, n) * smoothstep(0.02, 0.22, y) * (1.0 - smoothstep(0.6, 1.0, y)) * _Nuages;
                    float3 couleurNuage = lerp(_CouleurNuages.rgb, _CouleurSoleil.rgb * 1.3, saturate(lueur * 1.5));
                    col = lerp(col, couleurNuage, nuage * 0.75);
                }

                // Disque du soleil (tres lumineux : il "rayonne" avec le Bloom)
                float disque = smoothstep(0.99935, 0.99965, cosA);
                col += _CouleurSoleil.rgb * disque * 12.0;

                // Etoiles (la nuit seulement) : petits points ronds, pas des carres
                if (_Etoiles > 0.001 && y > 0.0)
                {
                    float2 g = float2(atan2(d.x, d.z), asin(saturate(y))) * 120.0;
                    float2 cel = floor(g);
                    float e = hash21(cel);
                    float2 centre = cel + 0.5 + (float2(hash21(cel + 7.1), hash21(cel + 3.7)) - 0.5) * 0.6;
                    float dist = length(g - centre);
                    float etoile = (1.0 - smoothstep(0.03, 0.12, dist)) * step(0.97, e);
                    col += etoile * (0.5 + 0.8 * frac(e * 37.0)) * smoothstep(0.04, 0.3, y) * _Etoiles;
                }

                // Sous l'horizon
                col = lerp(col, _Sol.rgb, saturate(-y * 5.0));

                // Petit tramage pour eviter les bandes de couleur
                col += (hash21(i.pos.xy) - 0.5) / 255.0;

                return fixed4(col * _Exposition, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
