// ============================================================================
// CHỨC NĂNG: VÙNG TẤN CÔNG VÀ ĐẠN CỦA QUÁI
// ============================================================================

using System;

namespace PaperFight.Realtime
{

    // === Shot ===
    public sealed class Shot
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public int Id, Damage;

        public bool Stone, Orb, ArrowDamage;

        public V2 Position, Velocity;

        public float Life = 8, Radius = .12f, GroundOffset = ArenaBattle.PlayerBodyOffset + ActorFootprint.PlayerOffsetY;
    }


    // === PlayerArrow ===
    public sealed class PlayerArrow
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public string AssetId = "projectile.arrow.basic";

        public int Id, Damage;

        public V2 Position, Velocity;

        public float Radius = .12f;

        public bool Ultimate;

        public float ChargeBonus = 1;

        public bool PulsedUltimate;

        public bool FullyCharged, RocketHead;
    }
}
