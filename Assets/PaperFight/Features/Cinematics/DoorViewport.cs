// ============================================================================
// CHỨC NĂNG: CHUYỂN CẢNH
// ============================================================================

using UnityEngine;

namespace PaperFight.Unity
{
    public sealed class DoorViewport : MonoBehaviour
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        RectTransform rect, viewport;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chuẩn bị khu vực hiển thị cửa chuyển cảnh theo cửa sổ game.
        // Luồng xử lý: Game lấy khung cửa và vùng hiển thị chính, đặt khung cửa ở giữa rồi điều chỉnh kích thước cho vừa vùng đó.
        void Awake()
        {
            rect = (RectTransform)transform;
            viewport = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            Fit();
        }

        // Tổng quan: Giữ khung cửa vừa vùng hiển thị sau mỗi lần cập nhật.
        // Luồng xử lý: Game kiểm tra và điều chỉnh kích thước khung cửa nếu cần.
        void LateUpdate() => Fit();

        // Tổng quan: Điều chỉnh khung cửa khi kích thước giao diện thay đổi.
        // Luồng xử lý: Nếu đã có khung cửa và vùng hiển thị, game cập nhật kích thước cho vừa.
        void OnRectTransformDimensionsChange()
        {
            if (rect && viewport)
                Fit();
        }

        // Tổng quan: Cho khung cửa có cùng kích thước với vùng hiển thị.
        // Luồng xử lý: Nếu viewport tồn tại và kích thước đang khác, game đổi kích thước rect cho khớp.
        void Fit()
        {
            if (viewport && rect.sizeDelta != viewport.rect.size)
                rect.sizeDelta = viewport.rect.size;
        }
    }
}
