// ============================================================================
// CHỨC NĂNG: CÔNG CỤ DÙNG CHUNG
// ============================================================================

namespace PaperFight.Realtime
{
    public static class ArenaBalance
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const double EnemyDamageMultiplier = .85;


        // ---------------- HÀM DÙNG CHUNG VÀ CÁCH XỬ LÝ ----------------
        // Tổng quan: Cho biết lượng máu cơ bản của người chơi.
        // Luồng xử lý: Game dùng mức 13 máu.
        // Dùng từ các thư mục Skills.
        public static int PlayerHealth() => 13;

        // Tổng quan: Cho biết lượng máu cơ bản của từng loại quái.
        // Luồng xử lý: Game xem kind rồi chọn: boss 520, Sweeper 60, Runner 48, Archer 40; các loại còn lại có 46 máu.
        // Dùng từ các thư mục GameLoop.
        // Gọi IsBoss trong EnemyRoster.cs.
        public static int EnemyHealth(EnemyKind kind) => EnemyRoster.IsBoss(kind) ? 520 : kind == EnemyKind.Sweeper ? 60 : kind == EnemyKind.Runner ? 48 : kind == EnemyKind.Archer ? 40 : 46;

        // Tổng quan: Tính máu của quái theo cấp tầng được cung cấp.
        // Luồng xử lý: Game lấy máu cơ bản của kind, giữ nguyên nếu floor không lớn hơn 0, tăng lên 1,55 lần nếu floor là 1 và 2,2 lần nếu cao hơn. Sau đó game làm tròn máu lên.
        // Dùng từ các thư mục Dungeon, Enemies.
        public static int ScaledHealth(EnemyKind kind, int floor) => (int)System.Math.Ceiling(EnemyHealth(kind) * (floor <= 0 ? 1 : floor == 1 ? 1.55 : 2.2));

        // Tổng quan: Cho biết sát thương cơ bản của quái theo loại và cách đánh.
        // Luồng xử lý: Boss gây 3 sát thương khi ranged cho biết đòn đánh xa, còn lại gây 4. Sweeper gây 3; các loại quái khác gây 2.
        // Dùng từ các thư mục Boss, Enemies.
        // Gọi IsBoss trong EnemyRoster.cs.
        public static int EnemyDamage(EnemyKind kind, bool ranged) => EnemyRoster.IsBoss(kind) ? (ranged ? 3 : 4) : kind == EnemyKind.Sweeper ? 3 : 2;
    }
}
