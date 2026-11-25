// ============================================================================
// CHỨC NĂNG: BOSS VÀ GIỚI THIỆU
// ============================================================================

using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        Image birdDusk;

        readonly Image[] birdGhosts = new Image[16];

        readonly float[] birdGhostAge = new float[16];

        int birdGhostCursor;

        float birdGhostClock;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị lớp làm tối và các bóng mờ cho chuyển động của boss chim.
        // Luồng xử lý: Game tạo lớp phủ ban đầu trong suốt cùng 16 hình bóng đang ẩn, đặt chúng vào khu vực trận và không để chúng cản thao tác của người chơi.
        // Gọi Panel, Rect trong UiFactory.cs.
        void PrepareBirdMotion()
        {
            birdDusk = UiFactory.Panel("Bird flight dusk", board, 0, 0, 1920, 1080, Color.clear);
            birdDusk.raycastTarget = false;
            birdDusk.rectTransform.SetSiblingIndex(actors.GetSiblingIndex());
            var layer = UiFactory.Rect("Bird fading flight poses", board, 0, 0, ArenaBattle.Width * Unit, ArenaBattle.Height * Unit);
            layer.SetSiblingIndex(actors.GetSiblingIndex());
            for (int i = 0; i < birdGhosts.Length; i++)
            {
                var image = UiFactory.Panel("Bird flight afterimage", layer, 0, 0, 1, 1, Color.white);
                image.raycastTarget = false;
                image.enabled = false;
                birdGhosts[i] = image;
            }
        }

        // Tổng quan: Xóa hiệu ứng chuyển động của boss chim đang hiện.
        // Luồng xử lý: Game đưa lớp phủ về trong suốt, ẩn các bóng mờ và đặt lại thời gian chờ tạo bóng.
        void ClearBirdMotion()
        {
            if (birdDusk)
                birdDusk.color = Color.clear;
            foreach (var image in birdGhosts)
                if (image)
                    image.enabled = false;
            birdGhostClock = 0;
        }

        // Tổng quan: Cập nhật lớp tối và bóng mờ khi boss chim bay hoặc lao.
        // Luồng xử lý: Nếu chưa có lớp phủ hoặc trận đấu thì game dừng. Nếu boss còn sống đang dùng chuỗi bổ nhào, màn hình tối dần; nếu không, lớp tối nhạt dần. Các bóng cũ mờ đi trong 0,32 giây; khi boss đang hiện và bay trong chiêu đặc biệt hoặc đang lao, game tạo thêm bóng theo hình và vị trí hiện tại khoảng mỗi 0,03 giây, nếu tìm được hình của boss.
        void RenderBirdMotion()
        {
            if (!birdDusk || battle == null)
                return;
            var bird = battle.Foes.FirstOrDefault(f => f.Hp > 0 && f.Kind == EnemyKind.Boss);
            bool special = bird != null && bird.Special == BossSpecial.SkyDive;
            birdDusk.rectTransform.anchoredPosition = -board.anchoredPosition;
            birdDusk.color = new Color(0, 0, 0, Mathf.MoveTowards(birdDusk.color.a, special ? .14f : 0, worldDelta * .8f));
            for (int i = 0; i < birdGhosts.Length; i++)
                if (birdGhosts[i] && birdGhosts[i].enabled)
                {
                    birdGhostAge[i] += worldDelta;
                    float fade = 1 - birdGhostAge[i] / .32f;
                    birdGhosts[i].enabled = fade > 0;
                    birdGhosts[i].color = new Color(.33f, .34f, .35f, Mathf.Max(0, fade) * .34f);
                }

            bool flying = bird != null && !bird.BossHidden && (special && bird.SpecialFlight > 0 || bird.LungeTime > 0);
            if (!flying)
            {
                birdGhostClock = 0;
                return;
            }

            birdGhostClock += worldDelta;
            if (birdGhostClock < .03f || !foeBodies.TryGetValue(bird, out var body))
                return;
            birdGhostClock = 0;
            int slot = birdGhostCursor++ % birdGhosts.Length;
            var ghost = birdGhosts[slot];
            ghost.sprite = body.sprite;
            ghost.enabled = true;
            birdGhostAge[slot] = 0;
            ghost.rectTransform.pivot = body.rectTransform.pivot;
            ghost.rectTransform.sizeDelta = body.rectTransform.sizeDelta;
            ghost.rectTransform.localScale = body.rectTransform.localScale;
            ghost.rectTransform.position = body.rectTransform.position;
            ghost.color = new Color(.33f, .34f, .35f, .34f);
        }
    }
}
