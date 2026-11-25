// ============================================================================
// CHỨC NĂNG: VÙNG TẤN CÔNG VÀ ĐẠN CỦA QUÁI
// ============================================================================

using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EnemyProjectileHaloGraphic : MaskableGraphic
    {
        // Tổng quan: Chuẩn bị ánh đỏ quanh đạn của quái.
        // Luồng xử lý: Khi tạo phần này, hàm không thực hiện thêm công việc nào.
        public EnemyProjectileHaloGraphic()
        {
        }

        // Tổng quan: Vẽ ánh đỏ quanh đạn.
        // Luồng xử lý: Game xóa hình cũ rồi vẽ năm vòng đỏ quanh tâm, nhạt dần về phía ngoài.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int ring = 0; ring < 5; ring++)
                for (int i = 0; i < 32; i++)
                {
                    float a = i * Mathf.PI / 16, b = (i + 1) * Mathf.PI / 16, r0 = 21 + ring * 4, r1 = r0 + 4;
                    int n = vh.currentVertCount;
                    var inside = new Color(1, .05f, .03f, .48f * (1 - ring / 5f));
                    var outside = new Color(1, .05f, .03f, .48f * (1 - (ring + 1) / 5f));
                    vh.AddVert(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r0, inside, Vector2.zero);
                    vh.AddVert(new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * r0, inside, Vector2.zero);
                    vh.AddVert(new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * r1, outside, Vector2.zero);
                    vh.AddVert(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r1, outside, Vector2.zero);
                    vh.AddTriangle(n, n + 1, n + 2);
                    vh.AddTriangle(n, n + 2, n + 3);
                }
        }
    }
}
