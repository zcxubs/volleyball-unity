// Blur searah gerak kamera saat layar digeser. Dipakai oleh RotationBlur.cs.
Shader "Hidden/Volleyball/RotationBlur"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _BlurVec; // xy = panjang blur dalam UV (total, dari ujung ke ujung)

            fixed4 frag(v2f_img i) : SV_Target
            {
                const int taps = 10;
                fixed4 sum = fixed4(0, 0, 0, 0);

                for (int k = 0; k < taps; k++)
                {
                    float t = (k / (taps - 1.0)) - 0.5;
                    sum += tex2D(_MainTex, i.uv + _BlurVec.xy * t);
                }

                return sum / taps;
            }
            ENDCG
        }
    }
    Fallback Off
}
