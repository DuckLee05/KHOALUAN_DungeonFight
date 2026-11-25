// ============================================================================
// CHỨC NĂNG: NGƯỜI CHƠI CHẾT
// ============================================================================

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        const float PlayerDeathDuration = 1.48f, DeathDimAlpha = .72f, DeathZoom = 1.25f;

        bool deathActive;

        int deathVersion;

        RectTransform deathLayer;

        Image deathShade;
        Vector3 deathBoardStart, deathFocus;





        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chuẩn bị lớp phủ đỏ cho cảnh nhân vật chết.
        // Luồng xử lý: Nếu lớp hiển thị đã có thì giữ lại. Nếu chưa, game tạo lớp đỏ trên bản đồ và dưới cửa chuyển cảnh, rồi ẩn đi cho đến khi cần.
        // Gọi Rect, Fill, Panel trong UiFactory.cs.
        void PreparePlayerDeath()
        {
            if (deathLayer)
                return;
            deathLayer = UiFactory.Rect("Player death cinematic", root, 0, 0, 1920, 1080);
            UiFactory.Fill(deathLayer);
            var c = deathLayer.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 480;
            deathShade = UiFactory.Panel("Death red shade", deathLayer, 0, 0, 1920, 1080, Color.clear);
            deathShade.raycastTarget = false;
            deathShade.gameObject.AddComponent<ViewportShade>();
            deathLayer.gameObject.SetActive(false);
        }

        // Tổng quan: Bắt đầu cảnh ninja ngã sau khi người chơi thua.
        // Luồng xử lý: Nếu cảnh đã chạy, chưa có trận hoặc trận chưa thua, game dừng. Khi bắt đầu, game tạm dừng trận, ẩn giao diện, vũ khí và các hiệu ứng liên quan, phát tiếng chết, đóng các bảng đang mở rồi giữ nhân vật trên bản đồ ở tư thế nhận đòn. Sau đó game hiện lớp cảnh và bắt đầu phát hình.
        // Gọi WorldPitch, Effect trong GameAudio.cs.
        // Gọi SetIndicatorsVisible trong ActionGame.EnemyViewPool.cs.
        // Gọi ClearDashTrail trong ActionGame.DashTrail.cs.
        // Gọi Clear trong UiFactory.cs, ClearDamageShake trong ActionGame.DamageShake.cs
        // và Apply trong NinjaSprites.cs để giữ đúng tư thế nhân vật.
        void BeginPlayerDeath()
        {
            if (deathActive || battle == null || !battle.Lost)
                return;
            deathActive = true;
            if (hud) hud.gameObject.SetActive(false);
            if (combatFx) combatFx.gameObject.SetActive(false);
            if (worldInteractionPrompt) worldInteractionPrompt.gameObject.SetActive(false);
            if (aimCursor) aimCursor.gameObject.SetActive(false);
            foreach (var view in enemyViewRecords.Values)
                view.SetIndicatorsVisible(false);
            transitioning = true;
            paused = true;
            PresentationClock.WorldScale = 0;
            battle.PlayerHitFlash = 0;
            worldDelta = playerDelta = 0;
            if (heroFlash)
                heroFlash.enabled = false;
            if (heroWeapon)
                heroWeapon.enabled = false;
            if (heroOffhandWeapon)
                heroOffhandWeapon.enabled = false;
            if (skillHalo)
                skillHalo.gameObject.SetActive(false);
            ClearDualBladeEffects();
            ClearSpecialCardViews();
            ResetShadowResidue();
            ClearDashTrail();
            if (lowHealthEdge)
                lowHealthEdge.enabled = false;
            if (gameAudio)
            {
                gameAudio.WorldPitch(1);
                gameAudio.Effect("player_death");
            }

            UiFactory.Clear(overlay);
            mapOpen = deckOpen = settingsOpen = false;
            ResetUltimatePresentation();
            ClearDamageShake();
            board.anchoredPosition = cameraBasePosition;
            deathBoardStart = board.localPosition;
            deathFocus = hero ? board.parent.InverseTransformPoint(hero.rectTransform.TransformPoint(hero.rectTransform.rect.center)) :
                root.rect.center;
            if (hero)
            {
                NinjaSprites.Apply(hero, NinjaSprites.Fallen, heroFacingLeft);
                hero.color = Color.white;
                hero.enabled = true;
            }
            deathLayer.gameObject.SetActive(true);
            deathLayer.SetAsLastSibling();
            RenderDeathFrame(0);
            StartCoroutine(PlayPlayerDeath(++deathVersion, battle));
        }

        // Tổng quan: Phát cảnh nhân vật chết rồi chuyển đến kết quả thua.
        // Luồng xử lý: Game cập nhật hình theo thời gian thực trong khoảng một giây rưỡi, chừng nào cảnh, trận và trang hiện tại vẫn còn phù hợp. Nếu cảnh bị hủy hoặc đã chuyển nơi khác, game dừng; nếu phát xong, game giữ hình đã ngã, lưu máu còn lại và hiện kết quả thua.
        // Gọi ShowResult trong ActionGame.Menus.cs.
        IEnumerator PlayPlayerDeath(int version, PaperFight.Realtime.ArenaBattle ended)
        {
            float age = 0;
            double began = Time.realtimeSinceStartupAsDouble;
            while (version == deathVersion && battle == ended && page == Page.Battle && age < PlayerDeathDuration)
            {
                RenderDeathFrame(age);
                yield return null;
                age = (float)(Time.realtimeSinceStartupAsDouble - began);
            }

            if (version != deathVersion || battle != ended || page != Page.Battle)
                yield break;
            RenderDeathFrame(PlayerDeathDuration);
            deathActive = false;
            hp = ended.Hp;
            ShowResult(false);
        }

        // Tổng quan: Hủy cảnh nhân vật chết và khôi phục góc nhìn trận đấu.
        // Gọi HideDefeatScreen trong ActionGame.Defeat.cs.
        // Luồng xử lý: Game đánh dấu cảnh cũ không còn hợp lệ, ẩn lớp cảnh và đưa khung trận về kích thước cùng vị trí ban đầu nếu có.
        void CancelPlayerDeath()
        {
            deathVersion++;
            deathActive = false;
            HideDefeatScreen();
            if (deathLayer)
                deathLayer.gameObject.SetActive(false);
            if (board)
            {
                board.localScale = Vector3.one;
                board.anchoredPosition = cameraBasePosition;
            }
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Tiến dần vào nhân vật đang đứng đờ và phủ đỏ cả bản đồ.
        // Luồng xử lý: Phóng khung trận quanh nhân vật để nó không trượt, rồi tăng độ đỏ từ từ.
        void RenderDeathFrame(float age)
        {
            float zoomProgress = Mathf.SmoothStep(0, 1, age / PlayerDeathDuration);
            float scale = Mathf.Lerp(1, DeathZoom, zoomProgress);
            board.localScale = new Vector3(scale, scale, 1);
            board.localPosition = deathFocus + (deathBoardStart - deathFocus) * scale;
            float fade = Mathf.SmoothStep(0, 1, (age - .12f) / 1.18f);
            deathShade.color = new Color(.34f, .008f, .024f, fade * DeathDimAlpha);
        }
    }
}
