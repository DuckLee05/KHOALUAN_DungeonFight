// ============================================================================
// CHỨC NĂNG: ÂM NHẠC VÀ ÂM THANH
// ============================================================================

using PaperFight.Realtime;

namespace PaperFight.Unity
{
    public static class SfxCatalog
    {
        // Tổng quan: Chọn mã âm thanh cho đòn song đao của player.
        // Luồng xử lý: Các đòn của player dùng âm thanh song đao từ bản full.
        public static string SkillCue(string id) => "dual_attack";
        // Tổng quan: Chỉnh âm lượng riêng của bom và các nhịp ulti.
        public static float EventGain(ArenaEvent e, string cue)
        {
            switch (cue)
            {
                case "Bomb": return .46f;
                case "laser": return .84f;
                case "sonic_boom": return .42f;
                case "player_dash": return .45f;
                default: return e.Signal == ArenaSignal.Swing || e.Signal == ArenaSignal.AttackSound && e.Friendly
                    ? GameAudio.WeaponVolume : 1f;
            }
        }

        // Tổng quan: Chọn mã âm thanh tương ứng với một sự kiện trong trận.
        // Luồng xử lý: Mỗi nhát kiếm phát tiếng riêng từ sự kiện Swing hoặc AttackSound của người chơi. Đòn trúng dùng tiếng quái bị đánh; các sự kiện còn lại không được chọn âm thanh trong phần này.
        public static string EventCue(ArenaEvent e)
        {
            switch (e.Signal)
            {
                case ArenaSignal.Swing:
                    return SkillCue(e.SkillId);
                case ArenaSignal.UltimateChargeStart:
                    return "start_ultimate";
                case ArenaSignal.UltimatePulse:
                    switch (e.SkillId)
                    {
                        case "boss_beam": return "laser";
                        case "boss_nova": return "sonic_boom";
                        case "boss_dive": return "player_dash";
                        default: return SkillCue(e.SkillId);
                    }
                case ArenaSignal.BombBlast:
                    return "Bomb";
                case ArenaSignal.AttackSound:
                    return e.Friendly ? SkillCue(e.SkillId) : null;
                case ArenaSignal.ProjectileCut:
                    return "projectile_cut";
                case ArenaSignal.Hit:
                    return "enemy_hit";
                default:
                    return null;
            }
        }
    }
}
