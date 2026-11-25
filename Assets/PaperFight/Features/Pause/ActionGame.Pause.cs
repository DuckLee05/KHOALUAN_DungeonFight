// ============================================================================
// CHỨC NĂNG: TẠM DỪNG
// ============================================================================

using PaperFight.Realtime;
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using System;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        // Trạng thái này cũng được mở hoặc đóng bởi Bản đồ, Bộ bài, Cài đặt và cảnh chuyển.
        bool paused;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Mở hoặc đóng màn tạm dừng.
        // Luồng xử lý: Game không đổi trạng thái khi đang chuyển cảnh, phát cảnh chết, ở menu hoặc rolling đang bật. Nếu đã tạm dừng, game trở lại; nếu chưa, game tạm dừng và hiện các nút tiếp tục, cài đặt và menu.
        // Nút trên HUD và Escape đến từ ActionGame.Hud.cs và ActionGame.FrameLoop.cs. Vòng xử lý trận đọc paused trong ActionGame.FrameLoop.cs.
        // Gọi ResumeScreen trong ActionGame.ScreenHelpers.cs.
        void TogglePause()
        {
            if (cinematicActive || deathActive || page == Page.Menu || rolling)
                return;
            if (paused)
            {
                ResumeScreen();
                return;
            }

            paused = true;
            DrawPausePanel();
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Hiện bảng Pause và ba lựa chọn của người chơi.
        // Luồng xử lý: Xóa nội dung phủ đang có, dựng bảng rồi nối các nút với Tiếp tục, Cài đặt và Menu chính.
        // Gọi ShowMenu trong ActionGame.Menus.cs.
        // Gọi ShowSettings trong ActionGame.Settings.cs.
        // Gọi Modal, ResumeScreen trong ActionGame.ScreenHelpers.cs.
        // Gọi Clear, Button trong UiFactory.cs.
        void DrawPausePanel()
        {
            UiFactory.Clear(overlay);
            var panel = Modal("PAUSED", "DUNGEON FIGHT");
            UiFactory.Button(panel, "RESUME", 355, 250, 350, 72, ResumeScreen, true, true);
            UiFactory.Button(panel, "SETTINGS", 355, 350, 350, 60, ShowSettings);
            UiFactory.Button(panel, "MAIN MENU", 355, 440, 350, 60, ShowMenu);
        }
    }
}
