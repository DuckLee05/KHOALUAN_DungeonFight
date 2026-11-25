// ============================================================================
// CHỨC NĂNG: ĐÁNH SONG ĐAO VÀ CHẠM ĐÒN
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------

        Cast dashResume;

        // Tổng quan: Cho biết mã kỹ năng của đòn được giữ lại để tiếp tục sau khi lướt.
        // Luồng xử lý: Nếu có đòn trong dashResume, game lấy mã kỹ năng của đòn đó; nếu không thì không có mã.
        public string DashResumeId => dashResume?.Skill.Id;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Tạm dừng các đòn của người chơi khi bắt đầu lướt và giữ những đòn có thể đánh lại.
        // Luồng xử lý: Game giữ lại lượt chưa đánh hết, tách vệt đang hiện rồi xếp các đòn còn lại chờ sau cú lướt.
        // Gọi CancelPlayerCast trong ArenaBattle.Casting.cs.
        void SuspendAttackForDash()
        {
            var retries = concurrentCasts.Concat(active == null ? Array.Empty<Cast>() : new[] { active }).Where(c => c.HitsDone < c.Skill.Hits && !(c.Swing && DualRush.IsSkill(c.Skill))).ToArray();
            DetachDualEffects();
            var waiting = pendingCasts.ToArray();
            CancelPlayerCast();
            dashResume = retries.LastOrDefault();
            foreach (var cast in retries.Take(Math.Max(0, retries.Length - 1)))
                pendingCasts.Enqueue(cast);
            foreach (var cast in waiting)
                pendingCasts.Enqueue(cast);
        }

        // Tổng quan: Tiếp tục các đòn đã giữ lại sau khi lướt.
        // Luồng xử lý: Nếu người chơi còn đang lướt, bị choáng hoặc đã thua, game chờ. Khi có thể tiếp tục, game lấy các đòn chờ và đòn trong dashResume, cập nhật lại hướng ngắm rồi tạo lượt xử lý mới cho từng đòn, giữ số lượt đã đánh và thông tin cần thiết. Các đòn được bắt đầu xử lý ngay.
        // Gọi AdvanceCast trong ArenaBattle.Hits.cs.
        // Gọi UpdateAim trong ArenaBattle.Movement.cs.
        void ResumeAttackAfterDash()
        {
            if (DashTime > 0 || Stun > 0 || Lost)
                return;
            var retries = pendingCasts.ToList();
            pendingCasts.Clear();
            if (dashResume != null)
                retries.Add(dashResume);
            dashResume = null;
            foreach (var prior in retries)
            {
                UpdateAim(prior.Skill.Reach);
                if (active != null)
                    concurrentCasts.Add(active);
                active = new Cast
                {
                    Skill = prior.Skill,
                    Id = ++nextCastId,
                    HitsDone = prior.HitsDone,
                    Time = prior.Skill.Windup + prior.HitsDone * prior.Skill.Gap,
                    Aim = Facing,
                    Charge = prior.Charge,
                    PlaybackSpeed = prior.PlaybackSpeed,
                    Combo = prior.Combo
                };
                AdvanceCast(0);
            }
        }
    }
}
