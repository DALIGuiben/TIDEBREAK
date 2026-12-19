Shader "Tidebreak/Animated Ocean"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ocean Surface", 2D) = "white" {}
        _DepthTex ("Shore Depth", 2D) = "black" {}
        _NoiseTex ("Tileable Current", 2D) = "gray" {}
        _Deep ("Deep Water", Color) = (.035,.16,.24,1)
        _Shallow ("Shallow Water", Color) = (.08,.42,.49,1)
        _Foam ("Shore Foam", Color) = (.55,.89,.86,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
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
            sampler2D _MainTex, _DepthTex, _NoiseTex;
            float4 _Deep, _Shallow, _Foam;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
            fixed4 frag(v2f i):SV_Target
            {
                float depth=tex2D(_DepthTex,i.uv).r;
                float2 uv=i.uv;
                float n1=tex2D(_NoiseTex,uv*3+float2(_Time.y*.018,_Time.y*.009)).r;
                float n2=tex2D(_NoiseTex,uv*5+float2(-_Time.y*.012,_Time.y*.017)).r;
                float wave=(n1+n2)*.5;
                float shallow=smoothstep(.015,.55,depth);
                float3 water=lerp(_Shallow.rgb,_Deep.rgb,shallow);
                water*=.91+wave*.20;
                float shore=1-smoothstep(.025,.10,depth);
                float foamBand=saturate(shore*(.25+.75*smoothstep(.35,.8,abs(frac(depth*14+_Time.y*.18)-.5)*2+n1*.22)));
                float glint=pow(saturate(wave-.78),7)*.45;
                water=lerp(water,_Foam.rgb,foamBand*.38);
                water+=glint*float3(.55,.9,.94);
                return fixed4(water,1)*i.color;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
