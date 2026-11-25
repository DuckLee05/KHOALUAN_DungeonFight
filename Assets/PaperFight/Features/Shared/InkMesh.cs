// ============================================================================
// CHỨC NĂNG: CÔNG CỤ DÙNG CHUNG
// ============================================================================

using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{

    // === InkMesh ===
    internal static class InkMesh
    {
        // Tổng quan: Thêm một mảnh hình bốn góc có màu vào hiệu ứng.
        // Luồng xử lý: Game nối bốn điểm a, b, c và d để tạo mảnh hình màu tint.
        // Dùng từ các thư mục EnemyAttacks.
        internal static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int n = vh.currentVertCount;
            vh.AddVert(a, tint, Vector2.zero);
            vh.AddVert(b, tint, Vector2.zero);
            vh.AddVert(c, tint, Vector2.zero);
            vh.AddVert(d, tint, Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }

        // Tổng quan: Thêm một nét có độ rộng vào hiệu ứng.
        // Luồng xử lý: Game tạo mảnh hình dọc từ a đến b theo màu tint và mức width.
        // Dùng từ các thư mục Cinematics, EnemyAttacks, PlayerMovement.
        internal static void Line(VertexHelper vh, Vector2 a, Vector2 b, Color tint, float width)
        {
            var dir = (b - a).normalized;
            var side = new Vector2(-dir.y, dir.x) * width;
            Quad(vh, a - side, a + side, b + side, b - side, tint);
        }
    }


    // === EnemyOrbGraphic ===
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EnemyOrbGraphic : MaskableGraphic
    {
        // Tổng quan: Chuẩn bị phần hình cầu đạn của quái.
        // Luồng xử lý: Khi tạo phần này, hàm không thực hiện thêm công việc nào.
        public EnemyOrbGraphic()
        {
        }

        // Tổng quan: Vẽ hình cầu đạn của quái.
        // Luồng xử lý: Game xóa hình cũ rồi vẽ ánh đỏ quanh ngoài, lõi sáng đỏ và các nét trắng ở giữa.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var glow = new Color(1, .12f, .1f, .36f);
            var white = new Color(1, .95f, .92f);
            var red = new Color(.84f, .1f, .09f);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12, b = (i + 1) * Mathf.PI / 12;
                Vector2 x = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), y = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                InkMesh.Quad(vh, x * 12, y * 12, y * 23, x * 23, glow);
                int n = vh.currentVertCount;
                vh.AddVert(Vector2.zero, white, Vector2.zero);
                vh.AddVert(x * 11, red, Vector2.zero);
                vh.AddVert(y * 11, red, Vector2.zero);
                vh.AddTriangle(n, n + 1, n + 2);
            }

            InkMesh.Line(vh, new Vector2(-7, 0), new Vector2(7, 0), white, 1.4f);
            InkMesh.Line(vh, new Vector2(0, -7), new Vector2(0, 7), white, 1.4f);
        }
    }
}
