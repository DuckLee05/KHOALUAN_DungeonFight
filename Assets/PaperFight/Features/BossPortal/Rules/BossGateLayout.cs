// ============================================================================
// CHỨC NĂNG: CỔNG BOSS VÀ QUA TẦNG
// ============================================================================

namespace PaperFight.Realtime
{
    public static class BossGateLayout
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const float Width = RoomGeometry.WallCellSize * 3;

        public const float ChestOffset = 2.7f;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Xác định vị trí cổng boss trong phòng.
        // Luồng xử lý: Game đặt cổng tại tâm của room.
        public static V2 Gate(RoomGeometry room) => room.Center;

        // Tổng quan: Xác định vị trí rương trong phòng boss.
        // Luồng xử lý: Game lấy tâm của room rồi dịch theo chiều dọc một khoảng ChestOffset.
        // Gọi V2 trong ArenaTypes.cs.
        public static V2 Chest(RoomGeometry room) => room.Center + new V2(0, ChestOffset);
    }
}
