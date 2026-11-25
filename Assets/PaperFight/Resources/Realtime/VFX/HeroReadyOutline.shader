Shader "PaperFight/UI/HeroReadyOutline"
{
    Properties
    {
        [PerRendererData] _MainTex("Texture",2D)="white" {}
        _RimTint("Outline tint", Color)=(1,1,1,0)
        _FrameUV("Sprite frame UV",Vector)=(0,0,1,1)
        _StencilComp("Stencil Comparison",Float)=8
        _Stencil("Stencil ID",Float)=0
        _StencilOp("Stencil Operation",Float)=0
        _StencilWriteMask("Stencil Write Mask",Float)=255
        _StencilReadMask("Stencil Read Mask",Float)=255
        _ColorMask("Color Mask",Float)=15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip("Use Alpha Clip",Float)=0
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True"}
        Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float4 world:TEXCOORD0;float2 uv:TEXCOORD1;};
            sampler2D _MainTex;
            float4 _ClipRect;
            float4 _FrameUV, _RimTint, _MainTex_TexelSize;
            v2f vert(appdata v){v2f o;o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;o.uv=v.uv;return o;}

            // Chỉ lấy alpha trong khung hiện tại để không rò hình của khung bên cạnh.
            float frameAlpha(float2 uv)
            {
                float2 inside = step(_FrameUV.xy,uv) * step(uv,_FrameUV.zw);
                return tex2D(_MainTex,clamp(uv,_FrameUV.xy,_FrameUV.zw)).a * inside.x * inside.y;
            }

            // Lấy trung bình theo tám hướng để quầng sáng tản ra ngoài thay vì có mép sắc.
            float ringAlpha(float2 uv, float radius)
            {
                float2 d = _MainTex_TexelSize.xy * radius;
                float2 corner = d * .7071;
                return (frameAlpha(uv + float2(d.x,0)) + frameAlpha(uv - float2(d.x,0))
                      + frameAlpha(uv + float2(0,d.y)) + frameAlpha(uv - float2(0,d.y))
                      + frameAlpha(uv + corner) + frameAlpha(uv - corner)
                      + frameAlpha(uv + float2(corner.x,-corner.y)) + frameAlpha(uv + float2(-corner.x,corner.y))) * .125;
            }

            fixed4 frag(v2f i):SV_Target
            {
                fixed4 body = tex2D(_MainTex,i.uv) * i.color;
                float rim = ringAlpha(i.uv, 3) * .63 + ringAlpha(i.uv, 6) * .27 + ringAlpha(i.uv, 10) * .10;
                float edge = smoothstep(0,.44,rim) * _RimTint.a * (1-body.a) * i.color.a;
                fixed4 c;
                c.a = body.a + edge;
                c.rgb = (body.rgb * body.a + _RimTint.rgb * edge) / max(.001,c.a);
                #ifdef UNITY_UI_CLIP_RECT
                c.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a-.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
