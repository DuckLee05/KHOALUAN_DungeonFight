// ============================================================================
// CHỨC NĂNG: QUÁI VÀ ĐỢT QUÁI
// ============================================================================

namespace PaperFight.Realtime
{
    public static class EnemyRoster
    {

        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Nhận biết một loại quái có phải boss hay không.
        // Luồng xử lý: Game xem kind có phải loại Boss; nếu đúng thì nhận là boss.
        public static bool IsBoss(EnemyKind kind) => kind == EnemyKind.Boss;

        // Tổng quan: Xác định loại quái từ thông tin bố trí trong phòng.
        // Luồng xử lý: Game đối chiếu kind với Runner, Archer, Mage và Boss để chọn loại tương ứng. Mọi trường hợp còn lại được chọn thành Sweeper.
        public static EnemyKind Kind(RoomObjectKind kind) => kind == RoomObjectKind.Runner ? EnemyKind.Runner : kind == RoomObjectKind.Archer ? EnemyKind.Archer : kind == RoomObjectKind.Mage ? EnemyKind.Mage : kind == RoomObjectKind.GloomToad ? EnemyKind.GloomToad : kind == RoomObjectKind.Boss ? EnemyKind.Boss : EnemyKind.Sweeper;

        // Tổng quan: Chọn loại boss cho tầng được yêu cầu.
        // Luồng xử lý: Hiện game luôn chọn Boss, bất kể floor là tầng nào.
        public static RoomObjectKind BossForFloor(int floor) => RoomObjectKind.Boss;
    }
}
