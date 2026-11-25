// ============================================================================
// CHỨC NĂNG: ÂM NHẠC VÀ ÂM THANH
// ============================================================================

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Ghi nhận âm thanh cho đòn đánh của quái.
        // Luồng xử lý: Game lấy vị trí, loại quái và thông tin đòn hiện tại của foe để báo cho phần âm thanh; bite hiện chưa làm thay đổi việc này.
        // Gọi ArenaEvent trong ArenaTypes.cs.
        void AttackSound(Foe foe, bool bite = false) => Events.Add(new ArenaEvent(ArenaSignal.AttackSound, foe.HurtCenter) { EnemyKind = foe.Kind, BossAttack = foe.BossSkill, BossSpecial = foe.Special });
    }
}
