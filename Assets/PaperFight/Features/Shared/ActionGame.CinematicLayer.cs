// ============================================================================
// CHỨC NĂNG: CÔNG CỤ DÙNG CHUNG
// ============================================================================

using PaperFight.Realtime;
using System.Collections;
using System.Linq;
using System;
using UnityEngine.UI;
using UnityEngine;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        bool cinematicActive;

        int cinematicVersion;

        RectTransform cinematicLayer;


        // ---------------- HÀM DÙNG CHUNG VÀ CÁCH XỬ LÝ ----------------
        // Tổng quan: Phóng hoặc thu khung trận trong lúc chuyển cảnh.
        // Luồng xử lý: Nếu có board, game nhớ vị trí ban đầu khi bắt đầu đổi kích thước, rồi chỉnh kích thước theo zoom và giữ chuyển động quanh giữa màn hình.
        // Dùng từ các thư mục Cinematics.
        void ApplyCinematicZoom(float zoom)
        {
            if (!board)
                return;
            if (!cinematicZoomApplied)
            {
                cinematicBoardPosition = board.anchoredPosition;
                cinematicZoomApplied = true;
            }

            var centre = new Vector2(root.rect.width * .5f, -root.rect.height * .5f);
            board.localScale = new Vector3(zoom, zoom, 1);
            board.anchoredPosition = centre + (cinematicBoardPosition - centre) * zoom;
        }

        // Tổng quan: Đưa khung trận về kích thước và vị trí trước chuyển cảnh.
        // Luồng xử lý: Nếu trước đó có đổi kích thước, game khôi phục board khi còn tồn tại rồi ghi nhận đã khôi phục.
        // Dùng từ các thư mục Cinematics.
        void RestoreCinematicZoom()
        {
            if (!cinematicZoomApplied)
                return;
            if (board)
            {
                board.localScale = Vector3.one;
                board.anchoredPosition = cinematicBoardPosition;
            }

            cinematicZoomApplied = false;
        }

        // Tổng quan: Tạo lớp hiển thị nằm trên trận đấu cho một cảnh chuyển.
        // Luồng xử lý: Game tạo lớp phủ theo name, cho phủ đầy màn hình và đặt lớp đó ở phía trên để hiển thị cảnh.
        // Dùng từ các thư mục Boss, Cinematics.
        // Gọi Rect, Fill trong UiFactory.cs.
        RectTransform NewCinematicLayer(string name)
        {
            var layer = UiFactory.Rect(name, root, 0, 0, 1920, 1080);
            UiFactory.Fill(layer);
            layer.SetAsLastSibling();
            var c = layer.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 500;
            layer.gameObject.AddComponent<GraphicRaycaster>();
            return layer;
        }

        // Tổng quan: Dọn lớp hiển thị của cảnh chuyển hiện tại.
        // Luồng xử lý: Game ẩn lớp đang dùng; nếu không phải lớp cửa được giữ lại để dùng tiếp thì xóa lớp đó. Sau đó game bỏ thông tin cảnh cửa và giới thiệu boss hiện tại.
        // Dùng từ các thư mục Boss, Cinematics.
        void ClearCinematicLayer()
        {
            if (cinematicLayer)
            {
                cinematicLayer.gameObject.SetActive(false);
                if (cinematicLayer != cachedDoorLayer)
                    Destroy(cinematicLayer.gameObject);
            }

            cinematicLayer = null;
            doorTransition = null;
            bossIntro = null;
        }

        // Tổng quan: Hủy cảnh chuyển đang chạy.
        // Luồng xử lý: Game đánh dấu cảnh cũ không còn hợp lệ, bỏ trạng thái đang chuyển, khôi phục kích thước khung trận và dọn lớp cảnh.
        // Dùng từ các thư mục Menus, Save.
        void CancelCinematic()
        {
            cinematicVersion++;
            cinematicActive = false;
            RestoreCinematicZoom();
            ClearCinematicLayer();
        }
    }
}
