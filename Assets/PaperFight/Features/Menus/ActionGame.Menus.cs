// ============================================================================
// CHỨC NĂNG: MENU CHÍNH VÀ KẾT QUẢ
// ============================================================================

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Đưa game về menu chính.
        // Luồng xử lý: Game dừng các cảnh và hiệu ứng đang chạy, dọn phần hiển thị trận và trạng thái lượt hiện tại, phát nhạc menu rồi dựng các nút chơi mới, tiếp tục, cài đặt và thoát. Nút tiếp tục chỉ được bật khi có tệp lưu.
        // Gọi ClearPresentation trong ActionGame.Presentation.cs.
        // Gọi PlayMusic trong GameAudio.cs.
        // Gọi HideCardRevealView trong ActionGame.CardAcquisition.cs.
        // Gọi CancelPlayerDeath trong ActionGame.PlayerDeath.cs.
        // Gọi ClearDamageShake trong ActionGame.DamageShake.cs.
        // Gọi CancelCinematic trong ActionGame.CinematicLayer.cs.
        // Gọi SetGameplayVisible trong ActionGame.ScreenHelpers.cs.
        // Gọi Clear trong UiFactory.cs.
        void ShowMenu()
        {
            ClearDamageShake();
            CancelPlayerDeath();
            mapOpen = false;
            if (gameAudio)
                gameAudio.PlayMusic("menu");
            CancelCinematic();
            cardAcquiring = false;
            cardRevealVersion++;
            HideCardRevealView();
            flowVersion++;
            page = Page.Menu;
            rolling = false;
            paused = false;
            settingsOpen = false;
            shopOpen = false;
            ClearPresentation();
            battle = null;
            loadout = null;
            ultimate = null;
            currentNode = null;
            runMap = null;
            inCorridor = false;
            arrivingPlayer = null;
            pendingWorldPosition = null;
            UiFactory.Clear(overlay);
            board.anchoredPosition = Vector2.zero;
            SetGameplayVisible(false);
            DrawMainMenu();
        }

        // Tổng quan: Hiện kết quả của lượt chơi.
        // Luồng xử lý: Game xóa bản lưu lượt, chuyển sang trạng thái thắng hoặc thua. Nếu thua, game dựng màn thất bại; nếu thắng, game dọn hình trận và hiện kết quả, số vàng cùng nút chơi mới hoặc về menu.
        // Gọi ClearPresentation trong ActionGame.Presentation.cs.
        // Gọi NewRun trong ActionGame.Run.cs.
        // Gọi MoneyReadout trong ActionGame.GoldHud.cs.
        // Gọi DrawDefeatScreen trong ActionGame.Defeat.cs.
        // Gọi ClearRunSave trong ActionGame.Save.cs.
        // Gọi Modal trong ActionGame.ScreenHelpers.cs.
        // Gọi Clear, Label, Button trong UiFactory.cs.
        void ShowResult(bool win)
        {
            ClearRunSave();
            page = win ? Page.Victory : Page.Defeat;
            paused = false;
            if (!win)
            {
                DrawDefeatScreen(false);
                return;
            }

            if (win)
                ClearPresentation();
            UiFactory.Clear(overlay);
            var panel = Modal(win ? "VICTORY" : "DEFEAT", win ? "RUN COMPLETE" : "TRY A DIFFERENT LOADOUT");
            UiFactory.Label("Stats", panel, "SLOTS " + unlockedSlots + "     CARDS " + pool.Count, 90, 250, 880, 90, 28, Ink, TextAnchor.MiddleCenter);
            MoneyReadout(panel, "Run money", gold, 390, 340, 280, 55);
            UiFactory.Button(panel, "NEW RUN", 365, 410, 330, 75, NewRun, true, true);
            UiFactory.Button(panel, "MAIN MENU", 365, 515, 330, 63, ShowMenu);
        }

        // Tổng quan: Thoát game và lưu cài đặt hiện tại.
        // Luồng xử lý: Nếu có cài đặt, game lưu trước. Trong trình chỉnh sửa, game dừng chạy; khi chạy bản game, game yêu cầu thoát ứng dụng.
        // Gọi Save trong GamePreferences.cs.
        void QuitGame()
        {
            if (preferences != null)
                preferences.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Dựng menu chính khi mở game hoặc quay về từ một lượt.
        // Luồng xử lý: Game dựng nền và các nút, bật Tiếp tục nếu tìm thấy tệp lưu rồi cập nhật thanh thông tin trận.
        // Gọi NewRun trong ActionGame.Run.cs.
        // Gọi RenderHud trong ActionGame.Hud.cs.
        // Gọi ContinueRun, HasRunSave trong ActionGame.Save.cs.
        // Gọi ShowSettings trong ActionGame.Settings.cs.
        // Gọi Sprite trong RealtimeAssets.cs.
        // Gọi Clear, Panel, Label, Line, Button trong UiFactory.cs.
        void DrawMainMenu()
        {
            menuRoot.gameObject.SetActive(true);
            UiFactory.Clear(menuRoot);
            UiFactory.Panel("Menu paper", menuRoot, 0, 0, 1920, 1080, new Color32(249, 247, 239, 255)).raycastTarget = false;
            var floor = RealtimeAssets.Sprite("Realtime/World/ink-floor");
            if (floor)
            {
                var wash = UiFactory.Panel("Faint dungeon sketch", menuRoot, 0, 0, 1920, 1080, new Color(1, 1, 1, .1f));
                wash.sprite = floor;
                wash.raycastTarget = false;
            }

            UiFactory.Label("Game title", menuRoot, "DUNGEON FIGHT", 225, 145, 1470, 155, 88, Ink, TextAnchor.MiddleCenter);
            UiFactory.Line(menuRoot, new Vector2(470, 330), new Vector2(1450, 330), Ink, 4);
            UiFactory.Button(menuRoot, "NEW RUN", 710, 470, 500, 86, NewRun, true, true);
            var resume = UiFactory.Button(menuRoot, "CONTINUE", 710, 572, 500, 78, ContinueRun);
            resume.interactable = HasRunSave();
            UiFactory.Button(menuRoot, "SETTINGS", 710, 680, 500, 74, ShowSettings);
            UiFactory.Button(menuRoot, "QUIT GAME", 710, 780, 500, 74, QuitGame);
            RenderHud();
        }
    }
}
