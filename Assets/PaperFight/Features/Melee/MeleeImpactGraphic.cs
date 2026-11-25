// ============================================================================
// CHỨC NĂNG: ĐÁNH SONG ĐAO VÀ CHẠM ĐÒN
// ============================================================================

using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MeleeImpactGraphic : MaskableGraphic
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        [System.NonSerialized]
        public MeleeImpact Impact;

        public float Unit = 96;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Tính kích thước vệt chạm theo mục tiêu và tỉ lệ hiển thị.
        // Luồng xử lý: Game lấy chiều dài của impact, điều chỉnh theo unit và mức kích thước gốc của hình.
        public static float ContactScale(MeleeImpact impact, float unit) => impact.Length * unit / 88;

        // Tổng quan: Chuẩn bị hình vệt chạm của đòn cận chiến.
        // Luồng xử lý: Khi tạo phần này, hàm không thực hiện thêm công việc nào.
        public MeleeImpactGraphic()
        {
        }

        // Tổng quan: Tính độ mờ của vệt chạm theo thời gian.
        // Luồng xử lý: Game giữ vệt rõ rồi làm mờ trong khoảng cuối trước khi hết thời gian tồn tại.
        public static float Opacity(float age) => Mathf.Clamp01((MeleeImpact.Lifetime - age) / .18f);

        // Tổng quan: Tính mức lớn của vệt chạm theo thời gian.
        // Luồng xử lý: Game cho vệt lớn dần từ 0,65 đến kích thước đầy đủ trong 0,045 giây.
        public static float Scale(float age) => Mathf.Lerp(.65f, 1, Mathf.Clamp01(age / .045f));

        // Tổng quan: Vẽ một nét nhọn của vệt đánh trúng.
        // Luồng xử lý: Game tạo hình theo length, width, vị trí y và màu tint.
        static void Blade(VertexHelper vh, float length, float width, float y, Color tint)
        {
            int n = vh.currentVertCount;
            vh.AddVert(new Vector2(-length, y), tint, Vector2.zero);
            vh.AddVert(new Vector2(-length * .24f, y - width), tint, Vector2.zero);
            vh.AddVert(new Vector2(length, y), tint, Vector2.zero);
            vh.AddVert(new Vector2(length * .18f, y + width), tint, Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }

        // Tổng quan: Vẽ vệt xanh nước và trắng khi đòn chạm quái.
        // Luồng xử lý: Game xóa hình cũ; nếu chưa có Impact thì dừng. Nếu có, game tính độ mờ và kích thước theo thời gian rồi chồng ba nét xanh nước, trắng và xanh nhạt.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            {
                vh.Clear();
                if (Impact == null)
                    return;
                float a = Opacity(Impact.Age), s = Scale(Impact.Age) * ContactScale(Impact, Unit);
                Blade(vh, 44 * s, 4.5f * s, 0, new Color(.04f, .67f, .94f, a * .8f));
                Blade(vh, 40 * s, 1.9f * s, 0, new Color(1, 1, 1, a));
                Blade(vh, 28 * s, .6f * s, 5 * s, new Color(.57f, .96f, 1, a * .65f));
            }
        }
    }
}
