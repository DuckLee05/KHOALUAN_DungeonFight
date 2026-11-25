// ============================================================================
// CHỨC NĂNG: MÁU, SÁT THƯƠNG VÀ PHẢN HỒI
// ============================================================================

using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ScreenVignetteGraphic : MaskableGraphic
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public float Strength;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Tính độ đậm của viền cảnh báo theo nhịp tim.
        // Luồng xử lý: Game dựa vào clock để tạo hai nhịp đậm nhạt lặp lại mỗi 1,8 giây, trên một mức viền nền.
        public static float HeartbeatStrength(float clock)
        {
            float phase = Mathf.Repeat(clock / 1.8f, 1);
            float a = (phase - .16f) / .065f, b = (phase - .34f) / .08f;
            return .20f + .40f * Mathf.Clamp01(Mathf.Exp(-a * a) + .55f * Mathf.Exp(-b * b));
        }

        // Tổng quan: Vẽ viền đỏ cảnh báo quanh màn hình.
        // Luồng xử lý: Game xóa hình cũ rồi tạo các lớp viền từ mép vào trong. Màu đỏ nhạt dần về phía giữa và độ đậm chung phụ thuộc vào Strength.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            float depth = Mathf.Min(r.width, r.height) * .23f;
            for (int band = 0; band < 12; band++)
            {
                float t = band / 12f, u = (band + 1) / 12f;
                var a = new Rect(r.xMin + depth * t, r.yMin + depth * t, r.width - depth * t * 2, r.height - depth * t * 2);
                var b = new Rect(r.xMin + depth * u, r.yMin + depth * u, r.width - depth * u * 2, r.height - depth * u * 2);
                Color ca = new Color(.87f, .015f, .025f, Strength * (1 - t) * (1 - t)), cb = ca;
                cb.a = Strength * (1 - u) * (1 - u);
                int n = vh.currentVertCount;
                vh.AddVert(new Vector2(a.xMin, a.yMin), ca, Vector2.zero);
                vh.AddVert(new Vector2(a.xMin, a.yMax), ca, Vector2.zero);
                vh.AddVert(new Vector2(a.xMax, a.yMax), ca, Vector2.zero);
                vh.AddVert(new Vector2(a.xMax, a.yMin), ca, Vector2.zero);
                vh.AddVert(new Vector2(b.xMin, b.yMin), cb, Vector2.zero);
                vh.AddVert(new Vector2(b.xMin, b.yMax), cb, Vector2.zero);
                vh.AddVert(new Vector2(b.xMax, b.yMax), cb, Vector2.zero);
                vh.AddVert(new Vector2(b.xMax, b.yMin), cb, Vector2.zero);
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    vh.AddTriangle(n + i, n + j, n + 4 + j);
                    vh.AddTriangle(n + i, n + 4 + j, n + 4 + i);
                }
            }
        }
    }
}
