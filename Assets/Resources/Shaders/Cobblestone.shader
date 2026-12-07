Shader "Astral Guardians/Cobblestone"
{
    Properties
    {
        _MainTex ("Stone surface", 2D) = "white" {}
        _Color ("Terrain tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 edge : TEXCOORD1;
            };

            Varyings vert(appdata_full v)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(v.vertex);
                output.uv = v.texcoord.xy;
                output.edge = v.texcoord1.xy;
                return output;
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                fixed4 stone = tex2D(_MainTex, input.uv) * _Color;
                float sideDistance = min(input.edge.x, 1.0 - input.edge.x);
                float grit = sin(dot(input.uv, float2(44.0, 51.0))) * sin(dot(input.uv, float2(-23.0, 61.0)));
                float edge = smoothstep(0.025, 0.16, sideDistance + grit * 0.023);
                stone.rgb *= lerp(0.72, 1.0, edge);
                stone.a *= edge * smoothstep(0.0, 1.0, input.edge.y);
                return stone;
            }
            ENDCG
        }
    }
}
