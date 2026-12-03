// ============================================================================
// CHỨC NĂNG: VÙNG TẤN CÔNG VÀ ĐẠN CỦA QUÁI
// ============================================================================

namespace PaperFight.Realtime
{

    // === Shot ===
    public sealed class Shot
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public int Id, Damage;

        public bool Orb, ArrowDamage;

        public V2 Position, Velocity;

        public float Life = 8, Radius = .12f, GroundOffset = ArenaBattle.PlayerBodyOffset + ActorFootprint.PlayerOffsetY;
    }

}
