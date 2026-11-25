Shader "PaperFight/UI/BlueBlast"
{
    Properties
    {
        [PerRendererData] _MainTex("Texture",2D)="white" {}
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
            // Đặt từng đỉnh của vùng sáng vào đúng chỗ trên màn hình để ánh sáng đi theo vệt kiếm.
            /* Luồng xử lý
               Nhận vị trí, màu và tọa độ ảnh của một đỉnh.
               ↓ Giữ vị trí gốc để bước tô màu còn biết phần nào bị khung UI cắt.
               ↓ Đổi vị trí sang tọa độ màn hình dùng để vẽ.
               ↓ Chuyển màu và tọa độ ảnh sang bước tô màu.
            */
            v2f vert(appdata v){v2f o;o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;o.uv=v.uv;return o;}
            // Tô phần sáng của nhát chém và làm nó biến mất ở vùng trong suốt hoặc ngoài khung giao diện.
            /* Luồng xử lý
               Lấy màu đã truyền từ các đỉnh.
               ↓ Nhân độ trong suốt của màu với độ trong suốt của ảnh hiệu ứng.
               ↓ Nếu đang bật cắt theo khung UI, giảm độ hiện ở ngoài khung.
               ↓ Nếu đang bật bỏ điểm ảnh trong suốt, loại điểm dưới ngưỡng 0,001.
               ↓ Trả màu cuối để cộng ánh sáng lên nền.
            */
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 c=i.color;
                fixed4 texel = tex2D(_MainTex, i.uv);
                // Giữ tương phản gốc của ảnh nổ rồi ánh xạ sang cobalt, cyan và trắng lạnh.
                float value = saturate(dot(texel.rgb, float3(.38, .54, .08)));
                fixed3 blue = lerp(float3(.055, .13, .37), float3(.13, .75, 1), smoothstep(.03,.67,value));
                c.rgb *= lerp(blue, float3(.90, 1, 1), smoothstep(.62,.97,value));
                c.a *= texel.a;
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
