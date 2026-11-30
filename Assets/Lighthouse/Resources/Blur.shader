// Dirty lamp-room glass: pass 0 blurs a downsampled copy of the view, pass 1 mixes it back in
// with a faint salty tint by _Amount (0 = clean glass, 1 = very dirty).
Shader "Lighthouse/Blur"
{
    Properties { _MainTex ("Tex", 2D) = "white" {} _BlurTex ("Blur", 2D) = "white" {} _Amount ("Amount", Range(0,1)) = 0 }
    SubShader
    {
        ZTest Always Cull Off ZWrite Off
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex; float4 _MainTex_TexelSize;
        sampler2D _BlurTex; float _Amount;
        struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
        v2f vert (appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                float2 d = _MainTex_TexelSize.xy * 1.5;
                fixed4 c = tex2D(_MainTex, i.uv) * 0.2;
                c += tex2D(_MainTex, i.uv + float2( d.x, 0)) * 0.1;
                c += tex2D(_MainTex, i.uv + float2(-d.x, 0)) * 0.1;
                c += tex2D(_MainTex, i.uv + float2(0,  d.y)) * 0.1;
                c += tex2D(_MainTex, i.uv + float2(0, -d.y)) * 0.1;
                c += tex2D(_MainTex, i.uv + d) * 0.1;
                c += tex2D(_MainTex, i.uv - d) * 0.1;
                c += tex2D(_MainTex, i.uv + float2(d.x, -d.y)) * 0.1;
                c += tex2D(_MainTex, i.uv + float2(-d.x, d.y)) * 0.1;
                return c;
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 sharp = tex2D(_MainTex, i.uv);
                fixed4 soft = tex2D(_BlurTex, i.uv);
                fixed3 salt = lerp(soft.rgb, soft.rgb * 0.85 + fixed3(0.06, 0.055, 0.04), _Amount);
                return fixed4(lerp(sharp.rgb, salt, saturate(_Amount * 1.2)), 1);
            }
            ENDCG
        }
    }
}
