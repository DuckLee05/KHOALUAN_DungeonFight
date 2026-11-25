// ============================================================================
// CHỨC NĂNG: DI CHUYỂN, NGẮM VÀ LƯỚT
// ============================================================================

using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AimReticleGraphic : MaskableGraphic
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        bool overEnemy;

        // Tổng quan: Cho biết dấu ngắm hiện đang được báo là ở trên quái không.
        // Luồng xử lý: Game dùng trạng thái overEnemy đã được cập nhật.
        public bool OverEnemy => overEnemy;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị phần hình dấu ngắm.
        // Luồng xử lý: Khi tạo phần này, hàm không thực hiện thêm công việc nào.
        public AimReticleGraphic()
        {
        }

        // Tổng quan: Cập nhật trạng thái dấu ngắm đang trỏ vào quái.
        // Luồng xử lý: Nếu target không đổi so với overEnemy, game giữ nguyên. Nếu thay đổi, game lưu trạng thái mới và yêu cầu vẽ lại dấu ngắm.
        public void SetTarget(bool target)
        {
            if (overEnemy == target)
                return;
            overEnemy = target;
            SetVerticesDirty();
        }

        // Tổng quan: Vẽ bốn nét xanh nước gọn và chừa trống tâm để thấy mục tiêu.
        // Luồng xử lý: Vẫn giữ màu xanh khi trỏ trúng quái, chỉ tăng độ sáng.
        // Gọi Line trong InkMesh.cs và dùng Tint trong BladeEnergyGraphic.cs.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Vector2 center = rectTransform.rect.center;
            var aqua = BladeEnergyGraphic.Tint;
            var tint = overEnemy ? Color.Lerp(aqua, Color.white, .60f) : aqua;
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * .5f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var start = center + direction * 8;
                var end = center + direction * 25;
                InkMesh.Line(vh, start, end, new Color(.015f, .09f, .14f, .90f), 5);
                InkMesh.Line(vh, start, end, tint, 2.5f);
            }
        }
    }
}
