// ============================================================================
// CHỨC NĂNG: BÀI VÀ DÃY KỸ NĂNG
// ============================================================================

using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PlayerSkillHaloGraphic : MaskableGraphic
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public Color Tint = new Color32(27, 188, 244, 255);


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị hình ánh sáng kỹ năng của người chơi.
        // Luồng xử lý: Khi tạo phần này, hàm không thực hiện thêm công việc nào.
        public PlayerSkillHaloGraphic()
        {
        }

        // Tổng quan: Vẽ vầng sáng và các tia phía sau người chơi.
        // Luồng xử lý: Game xóa hình cũ, tạo các lớp tròn từ giữa ra ngoài với màu và độ mờ thay đổi, rồi thêm 12 tia sáng quanh tâm.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var centre = rectTransform.rect.center;
            float radius = rectTransform.rect.width * .5f;
            const int segments = 48, bands = 8;
            // Tổng quan: Chọn màu và độ mờ tại một khoảng cách từ tâm vầng sáng.
            // Luồng xử lý: Game pha màu sáng với Tint theo t, làm ánh sáng giảm dần ra ngoài và thêm một vòng sáng quanh giữa; độ mờ còn phụ thuộc vào độ mờ chung của hình.
            Color Shade(float t)
            {
                var c = Color.Lerp(new Color(.32f, .87f, 1), Tint, Mathf.Clamp01(t * 1.7f));
                float ring = Mathf.Exp(-Mathf.Pow((t - .61f) / .14f, 2)) * .35f;
                c.a = (Mathf.Pow(1 - t, 1.6f) * .90f + ring) * color.a;
                return c;
            }

            for (int band = 0; band < bands; band++)
                for (int i = 0; i < segments; i++)
                {
                    float a = i * Mathf.PI * 2 / segments, b = (i + 1) * Mathf.PI * 2 / segments, t0 = band / (float)bands, t1 = (band + 1f) / bands;
                    var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var e = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                    int n = vh.currentVertCount;
                    vh.AddVert(centre + d * radius * t0, Shade(t0), Vector2.zero);
                    vh.AddVert(centre + e * radius * t0, Shade(t0), Vector2.zero);
                    vh.AddVert(centre + e * radius * t1, Shade(t1), Vector2.zero);
                    vh.AddVert(centre + d * radius * t1, Shade(t1), Vector2.zero);
                    vh.AddTriangle(n, n + 1, n + 2);
                    vh.AddTriangle(n, n + 2, n + 3);
                }

            for (int i = 0; i < 12; i++)
            {
                float angle = (i + .2f) * Mathf.PI * 2 / 12;
                var d = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var side = new Vector2(-d.y, d.x);
                var c = Color.Lerp(Tint, new Color(.40f, .90f, 1), .35f);
                c.a = .60f * color.a;
                var transparent = c;
                transparent.a = 0;
                int n = vh.currentVertCount;
                vh.AddVert(centre + d * radius * .48f - side * 2, c, Vector2.zero);
                vh.AddVert(centre + d * radius * .48f + side * 2, c, Vector2.zero);
                vh.AddVert(centre + d * radius * (i % 2 == 0 ? .96f : .80f), transparent, Vector2.zero);
                vh.AddTriangle(n, n + 1, n + 2);
            }
        }
    }
}
