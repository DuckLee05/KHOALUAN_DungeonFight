// ============================================================================
// CHỨC NĂNG: BÀI VÀ DÃY KỸ NĂNG
// ============================================================================

using PaperFight.Realtime;
using UnityEngine;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        const float SkillPressDuration = .20f, SkillHaloDuration = .24f;

        readonly float[] skillPress = new float[4];

        float skillHaloRemaining, levelArrowRemaining;

        PlayerSkillHaloGraphic skillHalo;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Xóa trạng thái các phản hồi của người chơi.
        // Luồng xử lý: Game đặt thời gian ánh sáng, mũi tên và các nút nhấn về 0 rồi ẩn ánh sáng. Nếu preserveWorld không được chọn, game cũng bỏ thông tin hình ánh sáng đang giữ.
        void ClearPlayerFeedback(bool preserveWorld)
        {
            skillHaloRemaining = levelArrowRemaining = 0;
            for (int i = 0; i < skillPress.Length; i++)
                skillPress[i] = 0;
            if (skillHalo)
                skillHalo.gameObject.SetActive(false);
            if (!preserveWorld)
                skillHalo = null;
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Ghi nhận hiệu ứng nhấn của một nút kỹ năng.
        // Luồng xử lý: Nếu slot nằm trong các nút được quản lý, game đặt thời gian hiệu ứng nhấn của nút đó thành 0,20 giây.
        void PressSkillButton(int slot)
        {
            if (slot >= 0 && slot < skillPress.Length)
                skillPress[slot] = SkillPressDuration;
        }

        // Tổng quan: Bắt đầu ánh sáng phía sau người chơi khi dùng kỹ năng.
        // Luồng xử lý: Nếu chưa có khu vực nhân vật hoặc trận, game dừng. Nếu chưa có hình ánh sáng, game tạo hình đó; sau đó game đặt thời gian hiện, chọn màu người chơi và cập nhật vị trí.
        // Gọi Rect trong UiFactory.cs.
        // Gọi PlayerColor trong ActionGame.SkillDeck.cs.
        void FlashSkillHalo()
        {
            if (!actors || battle == null)
                return;
            if (!skillHalo)
            {
                var host = UiFactory.Rect("Player skill flash behind body", actors, 0, 0, HeroHeight * 1.65f, HeroHeight * 1.65f);
                host.pivot = new Vector2(.5f, .5f);
                skillHalo = host.gameObject.AddComponent<PlayerSkillHaloGraphic>();
                skillHalo.raycastTarget = false;
            }

            skillHaloRemaining = SkillHaloDuration;
            skillHalo.Tint = new Color32(27, 188, 244, 255);
            PositionPlayerFeedback();
        }

        // Tổng quan: Cập nhật thời gian còn lại của các phản hồi người chơi.
        // Luồng xử lý: Game giảm thời gian ánh sáng và mũi tên theo dt, không để xuống dưới 0, rồi cập nhật vị trí hiển thị.
        void AnimatePlayerFeedback(float dt)
        {
            skillHaloRemaining = Mathf.Max(0, skillHaloRemaining - dt);
            levelArrowRemaining = Mathf.Max(0, levelArrowRemaining - dt);
            PositionPlayerFeedback();
        }

        // Tổng quan: Đặt và cập nhật ánh sáng kỹ năng theo người chơi.
        // Luồng xử lý: Game chỉ hiện ánh sáng khi đang ở trận và thời gian còn lại lớn hơn 0. Khi hiện, ánh sáng theo vị trí người chơi, lớn dần rồi mờ đi theo thời gian.
        // Gọi Place, ScreenPoint trong ActionGame.WorldViewTools.cs.
        void PositionPlayerFeedback()
        {
            bool playing = page == Page.Battle && battle != null;
            if (skillHalo)
            {
                skillHalo.gameObject.SetActive(playing && skillHaloRemaining > 0);
                if (playing && skillHaloRemaining > 0)
                {
                    float phase = 1 - skillHaloRemaining / SkillHaloDuration;
                    Place(skillHalo.rectTransform, ScreenPoint(battle.Player) + new Vector2(0, -HeroHeight * .49f));
                    skillHalo.rectTransform.localScale = Vector3.one * Mathf.Lerp(.80f, 1.12f, phase);
                    skillHalo.color = new Color(1, 1, 1, Mathf.Sin(Mathf.Clamp01(phase / .15f) * Mathf.PI * .5f) * (1 - phase));
                    skillHalo.SetVerticesDirty();
                }
            }
        }
    }
}
