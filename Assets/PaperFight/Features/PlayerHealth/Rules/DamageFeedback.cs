// ============================================================================
// CHỨC NĂNG: MÁU, SÁT THƯƠNG VÀ PHẢN HỒI
// ============================================================================

namespace PaperFight.Realtime
{
    public static class DamageFeedback
    {
        // Tổng quan: Kiểm tra một sự kiện có đủ điều kiện tạo phản hồi rung không.
        // Luồng xử lý: Game chỉ chọn sự kiện có e.Amount lớn hơn 0 và không phải sát thương từ mũi tên. Sau đó, sự kiện phải là đòn trúng, người chơi trúng đòn hoặc đỡ đòn với nội dung BLOCK.
        public static bool Shakes(ArenaEvent e) => e.Amount > 0 && !e.ArrowDamage && (e.Signal == ArenaSignal.Hit || e.Signal == ArenaSignal.PlayerHit || e.Signal == ArenaSignal.Guard && e.Text == "BLOCK");
    }
}
