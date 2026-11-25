// ============================================================================
// CHỨC NĂNG: BỘ BÀI SONG ĐAO CỦA PLAYER
// ============================================================================
using System;

namespace PaperFight.Realtime
{
    public static class PlayerSkills
    {
        public const string StormId = "db_storm_aura", ShurikenId = "db_wind_shuriken", BombId = "db_triple_burst";
        public const string BladeRainId = "db_blade_rain", ThousandCutsId = "db_thousand_cuts";
        public const string PlayerUltimateId = "player_tenfold";
        public static readonly Skill PlayerUltimate = new Skill(PlayerUltimateId, "Tenfold Shadow", SkillShape.Special,
            4, 5.25f, 0, hits: 20, ultimate: true, tier: 4);
        public static readonly Skill[] Basics =
        {
            Make("player_basic","Basic Attack",SkillShape.Sweep,6,1.35f,.395f,arc:146),
        };
        public static readonly Skill[] All =
        {
            new Skill(StormId, "Storm Aura", SkillShape.Special, 0, 4, 10, tier: 3, price: 165),
            new Skill(ShurikenId, "Gale Shuriken", SkillShape.Special, 8, 7, 3.4f, tier: 2),
            new Skill(BombId, "Triple Burst", SkillShape.Special, 7, 4, 4.2f, tier: 2),
            Make("db_quick_pair","Quick Pair",SkillShape.Sweep,3,1.4f,2.3f,starter:true,hits:2),
            Make("db_pierce_step","Pierce Step",SkillShape.Thrust,4,1.8f,2.5f,starter:true,advance:2.32f,stroke:.235f),
            Make("db_twirl","Twirl",SkillShape.Ring,3,1.35f,3.5f,starter:true,hits:2),
            Make("db_feint_guard","Feint Guard",SkillShape.Buff,0,0,0,shield:6),
            Make("db_crosscut","Crosscut",SkillShape.Sweep,4,1.5f,2.8f,tier:2,hits:2,arc:140),
            Make("db_flurry","Flurry",SkillShape.Sweep,3,1.55f,3.6f,tier:2,hits:3),
            Make("db_needle_dash","Needle Dash",SkillShape.Thrust,8,2.2f,3.2f,tier:2,advance:2.47f,stroke:.215f),
            Make("db_revolving_edge","Revolving Edge",SkillShape.Ring,5,1.55f,4.0f,tier:3,hits:3),
            new Skill(BladeRainId, "Blade Rain", SkillShape.Special, 7, 1.75f, 5.3f, hits: 4, tier: 2, price: 115),
            new Skill(ThousandCutsId, "Thousand Cuts", SkillShape.Special, 5, 3.15f, 12, hits: 10, tier: 3, price: 165),
        };

        // Tổng quan: Tạo thông số đòn của player từ bộ bài song đao bản full.
        // Luồng xử lý: Đòn có sát thương được cộng thêm lực. Đòn quét và xoay
        // có một bước áp sát mỗi nhát. Hai đòn phi giữ nguyên bước và nhịp riêng.
        static Skill Make(string id, string name, SkillShape shape, int damage, float reach, float cooldown,
            bool starter = false, int tier = 1, int hits = 1, float advance = 0, int shield = 0,
            bool finisher = false, float arc = 110, float stroke = .10f)
        {
            bool rush = shape == SkillShape.Thrust && advance > 0;
            bool basic = id == "player_basic";
            if (shape == SkillShape.Sweep || shape == SkillShape.Ring)
                advance = basic ? .24f : .19f;
            int strength = damage == 0 ? 0 : damage + Math.Max(1, (int)Math.Round(damage * .12)) + 1;
            return new Skill(id, name, shape, strength, reach * .78f, finisher ? 12 : cooldown,
                hits, advance, shield, starter: starter, price: tier == 1 ? 70 : tier == 2 ? 115 : tier == 3 ? 165 : 240,
                windup: rush ? .035f : basic ? .076f : .07f,
                stroke: rush ? stroke : basic ? .190f : .145f, gap: rush ? .12f : basic ? .125f : .17f,
                recovery: .025f, arc: shape == SkillShape.Sweep ? Math.Min(248, arc + 52) : arc, tier: tier);
        }

        // Tổng quan: Viết tác dụng của ba lá có hành vi riêng.
        internal static string SpecialHint(string id, int damage) => id == PlayerUltimateId ? damage + " DMG EACH\n20 DASHES · 1.5s" : id == StormId ? "5s · +2 DMG\n9 BOLTS PER VOLLEY"
            : id == ThousandCutsId ? damage + " DMG EACH\n10 CUTS · 0.4s"
            : id == BladeRainId ? damage + " DMG EACH\n4 WAVES · 3s"
            : id == ShurikenId ? damage + " DMG · PIERCE\nBRIEF STUN" : damage + " DMG EACH\n3 BLASTS";

        // Tổng quan: Lấy máu tối đa khi bắt đầu lượt.
        // Gọi PlayerHealth trong ArenaBalance.cs.
        public static int MaxHealth() => ArenaBalance.PlayerHealth();
    }
}
