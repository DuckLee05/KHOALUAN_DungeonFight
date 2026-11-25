// ============================================================================
// CHỨC NĂNG: QUÁI VÀ ĐỢT QUÁI
// ============================================================================

using System;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Tạo một con quái theo thông tin bố trí trong phòng và độ khó trận đấu.
        // Luồng xử lý: Game nhận loại, vị trí và kích thước từ item, tính máu theo loại quái, cấp trận và mức tăng máu của phòng rồi làm tròn lên. Với quái thường, game lưu cấp trận để tính sát thương; với boss, game đặt cấp đó về 0 và điều chỉnh mức sát thương theo cấp trận cùng mức tăng sát thương của phòng. Hai mức tăng của phòng đều không được thấp hơn 1.
        // Gọi WorldPosition trong RoomContent.cs.
        // Gọi Kind, IsBoss trong EnemyRoster.cs.
        // Gọi Foe trong Foe.cs.
        // Gọi ScaledHealth trong ArenaBalance.cs.
        Foe MakeEncounterFoe(RoomObjectData item)
        {
            var kind = EnemyRoster.Kind(item.kind);
            int health = (int)Math.Ceiling(ArenaBalance.ScaledHealth(kind, roomContent.encounterTier) * Math.Max(1, roomContent.healthScale));
            return new Foe(kind, roomContent.WorldPosition(item, Room), health, item.size)
            {
                EncounterTier = EnemyRoster.IsBoss(kind) ? 0 : roomContent.encounterTier,
                DifficultyDamageScale = Math.Max(1, roomContent.damageScale) * (EnemyRoster.IsBoss(kind) ? (roomContent.encounterTier <= 0 ? 1 : roomContent.encounterTier == 1 ? 1.5f : 2) : 1)
            };
        }
    }
}
