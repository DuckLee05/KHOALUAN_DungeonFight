// ============================================================================
// CHỨC NĂNG: DI CHUYỂN, NGẮM VÀ LƯỚT
// ============================================================================

using UnityEngine;
using UnityEngine.UI;
using PaperFight.Realtime;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        const float DashTrailLifetime = .42f;

        readonly Image[] dashTrail = new Image[24];

        readonly float[] dashTrailAge = new float[24];

        readonly Vector2[] dashTrailVelocity = new Vector2[24];

        float dashTrailClock, lastDashTime;

        int dashTrailCursor;

        RectTransform dashParticleLayer;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị các hình dùng làm vệt phía sau người chơi khi lướt.
        // Luồng xử lý: Game tạo lớp trong khu vực trận và 24 hình có thể dùng lại, đặt điểm chân rồi ẩn chúng cho đến khi cần.
        // Gọi Rect, Panel trong UiFactory.cs.
        void PrepareDashTrail()
        {
            dashParticleLayer = UiFactory.Rect("Reusable dash particles", board, 0, 0, ArenaBattle.Width * Unit, ArenaBattle.Height * Unit);
            for (int i = 0; i < dashTrail.Length; i++)
            {
                var image = UiFactory.Panel("Dash pose particle", dashParticleLayer, 0, 0, HeroWidth, HeroHeight, Color.white);
                image.raycastTarget = false;
                image.rectTransform.pivot = new Vector2(.5f, 0);
                image.enabled = false;
                dashTrail[i] = image;
            }
        }

        // Tổng quan: Xóa các vệt lướt đang hiện và đặt lại nhịp tạo vệt.
        // Luồng xử lý: Game đưa thời gian theo dõi về 0 và ẩn những hình vệt đã tạo.
        void ClearDashTrail()
        {
            lastDashTime = dashTrailClock = 0;
            foreach (var image in dashTrail)
                if (image)
                    image.enabled = false;
        }

        // Tổng quan: Cho các vệt lướt di chuyển và mờ dần.
        // Luồng xử lý: Game tăng thời gian của từng vệt đang hiện; nếu đã đủ 0,42 giây hoặc không còn ở màn trận thì ẩn. Những vệt còn lại tiếp tục dịch chuyển và mờ đi.
        void AnimateDashTrail(float dt)
        {
            for (int i = 0; i < dashTrail.Length; i++)
            {
                var image = dashTrail[i];
                if (!image || !image.enabled)
                    continue;
                dashTrailAge[i] += dt;
                if (dashTrailAge[i] >= DashTrailLifetime || page != Page.Battle)
                {
                    image.enabled = false;
                    continue;
                }

                image.rectTransform.anchoredPosition += dashTrailVelocity[i] * dt;
                image.color = new Color(.30f, .34f, .33f, (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((dashTrailAge[i] - .035f) / (DashTrailLifetime - .035f)))) * .36f);
            }
        }

        // Tổng quan: Tạo các hình vệt khi người chơi đang lướt.
        // Luồng xử lý: Nếu đã hết lướt, game đặt lại nhịp tạo vệt. Trong lúc lướt, game dùng lại các hình đã chuẩn bị để tạo một bóng người và một dấu tròn khoảng mỗi 0,03 giây, đặt chúng gần vị trí người chơi và cho chúng di chuyển ngược hướng DashHeading.
        // Gọi Place, ScreenPoint trong ActionGame.WorldViewTools.cs.
        void RenderDashTrail()
        {
            if (battle.DashTime <= 0)
            {
                lastDashTime = 0;
                dashTrailClock = 0;
                return;
            }

            if (battle.DashTime > lastDashTime)
                dashTrailClock = .03f;
            lastDashTime = battle.DashTime;
            dashTrailClock += playerDelta;
            if (dashTrailClock < .03f)
                return;
            dashTrailClock = 0;
            for (int j = 0; j < 2; j++)
            {
                int i = dashTrailCursor++ % dashTrail.Length;
                var image = dashTrail[i];
                if (!image)
                    continue;
                image.enabled = true;
                dashTrailAge[i] = 0;
                if (j == 0)
                    NinjaSprites.Apply(image, NinjaSprites.Dash, heroFacingLeft);
                else
                {
                    image.sprite = circle;
                    image.rectTransform.pivot = new Vector2(.5f, 0);
                    image.rectTransform.sizeDelta = new Vector2(24, 7);
                    image.rectTransform.localScale = Vector3.one;
                }
                Place(image.rectTransform, ScreenPoint(battle.Player) + new Vector2(j * 8, 0));
                var direction = battle.DashHeading;
                dashTrailVelocity[i] = new Vector2(-direction.X * 80, direction.Y * 80 + (i % 2 == 0 ? 22 : -22));
                image.color = new Color(.30f, .34f, .33f, .36f);
            }
        }
    }
}
