// Cielo de cada planeta: degradado (cenit - horizonte - suelo) con disco solar y resplandor.
// El color del horizonte se iguala al de la niebla para que el terreno se funda con el cielo.
Shader "MisionPlanetaria/CieloDegradado"
{
    Properties
    {
        _Arriba ("Cenit", Color) = (0.2, 0.4, 0.8, 1)
        _Horizonte ("Horizonte", Color) = (0.7, 0.8, 0.9, 1)
        _Abajo ("Suelo", Color) = (0.3, 0.3, 0.3, 1)
        _Potencia ("Curva del degradado", Float) = 0.6
        _SolColor ("Color del Sol", Color) = (1, 0.95, 0.85, 1)
        _SolTam ("Tamano del Sol (0 = sin disco)", Float) = 0.0008
        _Resplandor ("Resplandor", Float) = 0.35
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Arriba, _Horizonte, _Abajo, _SolColor;
            float _Potencia, _SolTam, _Resplandor;

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                fixed4 c = d.y >= 0
                    ? lerp(_Horizonte, _Arriba, pow(saturate(d.y), _Potencia))
                    : lerp(_Horizonte, _Abajo, pow(saturate(-d.y), 0.35));
                float s = dot(d, normalize(_WorldSpaceLightPos0.xyz));
                if (_SolTam > 0)
                {
                    c.rgb += _SolColor.rgb * smoothstep(1 - _SolTam, 1 - _SolTam * 0.6, s);
                    c.rgb += _SolColor.rgb * _Resplandor * pow(saturate(s), 48);
                }
                return c;
            }
            ENDCG
        }
    }
}
