// ============================================================================
// CHỨC NĂNG: MENU CHÍNH VÀ KẾT QUẢ
// ============================================================================

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        CanvasGroup defeatScreen;

        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Ẩn bảng Defeat ngay khi bắt đầu lượt mới hoặc quay về menu.
        // Luồng xử lý: Tắt cả hình lẫn nút trong khung hiện tại trước khi Unity xóa bảng.
        void HideDefeatScreen()
        {
            if (!defeatScreen)
                return;
            defeatScreen.gameObject.SetActive(false);
            Destroy(defeatScreen.gameObject);
            defeatScreen = null;
        }

        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Dựng màn hình thất bại.
        // Luồng xử lý: Game xóa bảng cũ, hiện chữ thua cùng số ô và số lá, rồi tạo nút chơi lượt mới hoặc về menu. practice hiện không làm thay đổi màn hình này.
        // Gọi NewRun trong ActionGame.Run.cs.
        // Gọi ShowMenu trong ActionGame.Menus.cs.
        // Gọi Clear, Rect, Fill, Label, Button trong UiFactory.cs.
        void DrawDefeatScreen(bool practice)
        {
            HideDefeatScreen();
            UiFactory.Clear(overlay);
            var screen = UiFactory.Rect("Defeat over final red zoom", overlay, 0, 0, 1920, 1080);
            UiFactory.Fill(screen);
            var layer = screen.gameObject.AddComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingOrder = 700;
            screen.gameObject.AddComponent<GraphicRaycaster>();
            defeatScreen = screen.gameObject.AddComponent<CanvasGroup>();
            Cursor.visible = true;
            var title = UiFactory.Label("Defeat title", screen, "DEFEAT", 280, 275, 1360, 125, 86, new Color(.98f, .94f, .87f), TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            UiFactory.Label("Defeat run stats", screen, "SLOTS " + unlockedSlots + "     CARDS " + pool.Count, 310, 420, 1300, 60, 27, new Color(.92f, .83f, .79f), TextAnchor.MiddleCenter);
            UiFactory.Button(screen, "NEW RUN", 710, 560, 500, 76, NewRun, true, true);
            UiFactory.Button(screen, "MAIN MENU", 710, 667, 500, 66, ShowMenu);
            StartCoroutine(FadeInDefeat(defeatScreen));
        }

        // Tổng quan: Hiện chữ và nút từ từ sau khi góc nhìn đã phóng tới nhân vật.
        // Luồng xử lý: Chạy theo thời gian thực và chỉ nhận thao tác khi bảng đã hiện rõ.
        IEnumerator FadeInDefeat(CanvasGroup screen)
        {
            const float duration = .58f;
            screen.interactable = false;
            screen.blocksRaycasts = false;
            for (float age = 0; screen && screen.gameObject.activeSelf && age < duration; age += Time.unscaledDeltaTime)
            {
                screen.alpha = Mathf.SmoothStep(0, 1, age / duration);
                yield return null;
            }
            if (screen && screen.gameObject.activeSelf)
            {
                screen.alpha = 1;
                screen.interactable = true;
                screen.blocksRaycasts = true;
            }
        }
    }
}
