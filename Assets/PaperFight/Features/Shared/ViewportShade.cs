// ============================================================================
// CHỨC NĂNG: CÔNG CỤ DÙNG CHUNG
// ============================================================================

using UnityEngine;

namespace PaperFight.Unity
{
    public sealed class ViewportShade : MonoBehaviour
    {
        // Tổng quan: Chuẩn bị lớp che phủ rộng cho màn hình.
        // Luồng xử lý: Game đặt lớp che ở giữa và cho nó kích thước lớn để phủ vùng hiển thị.
        void Awake()
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(32768, 32768);
        }
    }
}
