// ============================================================================
// CHỨC NĂNG: THÔNG BÁO DỌN XONG PHÒNG
// ============================================================================
using System.Collections;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {
        // Tổng quan: Hiện chữ trên HUD và phát tiếng báo khi phòng hết mọi đợt quái.
        // Gọi từ CompleteCurrentRoom trong ActionGame.Run.cs. Dùng Effect trong GameAudio.cs.
        void ShowRoomClearNotice()
        {
            if (!hud)
                return;
            if (gameAudio)
                gameAudio.Effect("clear", gain: 1.65f);
            var notice = UiFactory.Rect("Room clear notice", hud, 710, 154, 500, 112);
            var fade = notice.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 0;
            fade.blocksRaycasts = false;
            fade.interactable = false;
            var title = UiFactory.Label("CLEAR", notice, "CLEAR", 0, 0, 500, 94, 78,
                Color.white, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            var outline = title.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.055f, .12f, .16f, .95f);
            outline.effectDistance = new Vector2(3, -3);
            UiFactory.Panel("Underline shadow", notice, 142, 91, 216, 7, outline.effectColor);
            UiFactory.Panel("Underline", notice, 146, 90, 208, 3, new Color(.62f, .93f, 1));
            StartCoroutine(FadeRoomClearNotice(fade, battle));
        }

        // Tổng quan: Giữ chữ một lát rồi làm mờ theo thời gian thực. Đổi phòng thì dọn ngay.
        IEnumerator FadeRoomClearNotice(CanvasGroup notice, ArenaBattle roomBattle)
        {
            float start = Time.unscaledTime;
            while (notice && battle == roomBattle && page == Page.Battle)
            {
                float age = Time.unscaledTime - start;
                if (age >= 1.45f)
                    break;
                notice.alpha = Mathf.SmoothStep(0, 1, age / .13f)
                    * (1 - Mathf.SmoothStep(0, 1, (age - .94f) / .51f));
                yield return null;
            }
            if (notice)
                Destroy(notice.gameObject);
        }
    }
}
