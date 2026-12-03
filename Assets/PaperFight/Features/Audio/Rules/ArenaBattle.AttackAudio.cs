// ============================================================================
// CHỨC NĂNG: ÂM NHẠC VÀ ÂM THANH
// ============================================================================

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Ghi nhận âm thanh cho đòn đánh của quái.
        // Luồng xử lý: Game lấy vị trí và loại quái từ foe để báo cho phần âm thanh.
        // Gọi ArenaEvent trong ArenaTypes.cs.
        void AttackSound(Foe foe) => Events.Add(new ArenaEvent(ArenaSignal.AttackSound, foe.HurtCenter) { EnemyKind = foe.Kind });
    }
}
