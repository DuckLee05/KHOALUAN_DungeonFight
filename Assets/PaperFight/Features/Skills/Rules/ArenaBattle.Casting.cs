// ============================================================================
// CHỨC NĂNG: BÀI VÀ DÃY KỸ NĂNG
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Thử sử dụng đòn đánh cơ bản của người chơi.
        // Luồng xử lý: Game chọn đòn cơ bản rồi chuyển lượng nạp charge sang bước kiểm tra và sử dụng đòn; kết quả cho biết lệnh có được chấp nhận không.
        // Gọi BasicFor trong SkillCatalog.cs.
        public bool UseBasic(float charge = 0) => Use(Skills.BasicFor(), -1, charge);

        // Tổng quan: Một lá mới chỉ ngắt đòn thường, các kỹ năng trước đó vẫn chạy riêng.
        void InterruptBasicCast()
        {
            if (active?.Skill.Id == Skills.Basic.Id)
                active = null;
            if (dashResume?.Skill.Id == Skills.Basic.Id)
                dashResume = null;
            concurrentCasts.RemoveAll(cast => cast.Skill.Id == Skills.Basic.Id);
            for (int i = pendingCasts.Count; i > 0; i--)
            {
                var waiting = pendingCasts.Dequeue();
                if (waiting.Skill.Id != Skills.Basic.Id)
                    pendingCasts.Enqueue(waiting);
            }
            DualEffects.RemoveAll(effect => effect.Skill.Id == Skills.Basic.Id);
        }

        // Tổng quan: Thử sử dụng chiêu cuối đang trang bị.
        // Luồng xử lý: Game thử dùng ulti đã trang bị; khi bắt đầu, ulti tự ngắt các đòn đang thi triển.
        // Gọi UsePulsedUltimate trong ArenaBattle.PulsedUltimates.cs.
        // Gọi IsPulsedUltimate trong UltimateSkills.cs.
        public bool UseUltimate()
        {
            return Skills.BaseId(UltimateId) == PlayerSkills.PlayerUltimateId
                ? UsePlayerUltimate() : Skills.IsUltimate(UltimateId) && UsePulsedUltimate();
        }

        // Tổng quan: Kiểm tra và thực hiện một kỹ năng của người chơi.
        // Luồng xử lý: Nếu người chơi đã thua, đã qua cửa, đang choáng, đang lướt, đang tung chiêu cuối hoặc kỹ năng còn thời gian hồi, game từ chối dùng. Nếu được dùng, game đặt thời gian hồi và bắt đầu đòn.
        // Gọi ArenaEvent trong ArenaTypes.cs.
        // Gọi CooldownDuration, UpgradedAmount trong ArenaBattle.SkillProgress.cs.
        bool Use(Skill skill, int slot, float charge = 0)
        {
            if (Lost || ExitedDoor.HasValue || Stun > 0 || DashTime > 0 || HasUltimateMotion || SupportPickup.IsPickup(skill))
                return false;
            if (slot == -1 && BasicCooldown > 0 || slot >= 0 && Cooldowns[slot] > 0)
                return false;
            if (slot == -1)
                BasicCooldown = SkipPlayerCooldowns ? 0 : CooldownDuration(skill);
            else if (slot >= 0)
                Cooldowns[slot] = SkipPlayerCooldowns ? 0 : CooldownDuration(skill);
            if (skill.Ultimate)
                UltimateCharge = 0;
            Events.Add(new ArenaEvent(ArenaSignal.Used, Player, 0, skill.Name) { SkillId = skill.Id });
            if (skill.Shape == SkillShape.Special)
                UseSpecialCard(skill);
            else
                StartCast(skill, charge);
            return true;
        }

        // Tổng quan: Chuẩn bị một lượt ra đòn và đưa lượt đó vào xử lý.
        // Luồng xử lý: Game lưu kỹ năng, lượng nạp charge trong khoảng từ 0 đến 1, tốc độ và chuỗi đòn được cung cấp. Nếu đang có đòn khác hoạt động, game giữ lại đòn đó để tiếp tục xử lý, rồi bắt đầu đòn mới.
        void StartCast(Skill skill, float charge = 0, float playbackSpeed = 1, ComboRun combo = null)
        {
            var cast = new Cast
            {
                Skill = skill,
                Id = ++nextCastId,
                Charge = Math.Max(0, Math.Min(1, charge)),
                PlaybackSpeed = playbackSpeed,
                Combo = combo,
                CallsStorm = StormTime > 0,
                FollowTarget = FollowTargetForCast()
            };
            if (active != null)
                concurrentCasts.Add(active);
            ActivateCast(cast);
        }

        // Tổng quan: Bắt đầu xử lý một lượt ra đòn đã chuẩn bị.
        // Luồng xử lý: Game cập nhật hướng ngắm theo tầm của kỹ năng, ghi hướng hiện tại cho cast rồi đưa đòn này vào hoạt động và xử lý bước đầu ngay.
        // Gọi AdvanceCast trong ArenaBattle.Hits.cs.
        // Gọi UpdateAim trong ArenaBattle.Movement.cs.
        void ActivateCast(Cast cast)
        {
            UpdateAim(cast.Skill.Reach);
            cast.Aim = Facing;
            active = cast;
            AdvanceCast(0);
        }

        // Tổng quan: Hủy các đòn đang dùng hoặc chờ dùng của người chơi.
        // Luồng xử lý: Nếu có đòn chính hoặc đòn đang chờ và reportInterrupt bật, game báo đòn bị ngắt. Game tách những vệt song đao đã hiện khỏi player rồi xóa đòn đang hoạt động, các đòn đồng thời, đòn chờ và đòn định tiếp tục sau khi lướt.
        // Gọi ArenaEvent trong ArenaTypes.cs.
        void CancelPlayerCast(bool reportInterrupt = true)
        {
            if (reportInterrupt && (active != null || pendingCasts.Count > 0))
                Events.Add(new ArenaEvent(ArenaSignal.Interrupted, Player, 0, "INTERRUPTED"));
            DetachDualEffects();
            active = null;
            concurrentCasts.Clear();
            pendingCasts.Clear();
            dashResume = null;
        }
    }
}
