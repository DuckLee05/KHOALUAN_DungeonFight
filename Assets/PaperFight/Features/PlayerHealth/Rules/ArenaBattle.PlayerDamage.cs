// ============================================================================
// CHỨC NĂNG: MÁU, SÁT THƯƠNG VÀ PHẢN HỒI
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        float contactPressure, contactGrace;

        double enemyDamageRemainder = .5;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Cho người chơi nhận một đòn không áp mức điều chỉnh sát thương của quái.
        // Luồng xử lý: Game chuyển damage và source sang bước xử lý sát thương chung, với thông tin đòn này không được tính là đòn của quái.
        public void HitPlayer(int damage, V2 source) => HitPlayer(damage, source, false);

        const float UltimateProtectionDuration = 1f;
        float ultimateProtection;

        // Tổng quan: Cho miễn sát thương một giây sau khi ulti kết thúc, không phát hiệu ứng.
        void StartUltimateProtection() => ultimateProtection = UltimateProtectionDuration;

        // Tổng quan: Xử lý sát thương, giáp và phản ứng khi người chơi nhận đòn.
        // Luồng xử lý: Nếu người chơi đã thua hoặc đang lướt, game bỏ qua đòn. Với đòn của quái, game điều chỉnh sát thương và giữ phần lẻ để tính vào những lần sau; sau đó giáp hấp thụ trước và phần còn lại trừ vào máu. Game ghi nhận lượng giáp chặn và máu mất; nếu mất máu, người chơi bị ngắt đòn, choáng và đẩy ra xa source. Khi máu về 0, game ghi nhận thua.
        // Gọi ArenaEvent trong ArenaTypes.cs.
        // Gọi CancelPlayerCast trong ArenaBattle.Casting.cs.
        public void HitPlayer(int damage, V2 source, bool enemy, bool arrowDamage = false)
        {
            // Mọi ulti bảo vệ máu và giáp trong toàn bộ lúc lấy đà, tung chiêu và một giây sau đó.
            if (SuppressPlayerDamage || HasUltimateMotion || ultimateProtection > .00001f)
                return;
            if (Lost || DashTime > 0)
                return;
            if (enemy)
            {
                double scaled = damage * ArenaBalance.EnemyDamageMultiplier + enemyDamageRemainder;
                damage = (int)Math.Floor(scaled + 1e-9);
                enemyDamageRemainder = scaled - damage;
            }

            int temporary = 0;
            int permanent = Math.Min(Shield, damage - temporary);
            Shield -= permanent;
            int blocked = temporary + permanent;
            int amount = damage - blocked;
            Hp = Math.Max(0, Hp - amount);
            if (blocked > 0)
                Events.Add(new ArenaEvent(ArenaSignal.Guard, Player, blocked, "BLOCK") { ArrowDamage = arrowDamage });
            if (amount > 0)
            {
                PlayerHitFlash = .14f;
                Events.Add(new ArenaEvent(ArenaSignal.PlayerHit, Player, amount) { ArrowDamage = arrowDamage });
            }

            if (amount > 0)
            {
                CancelPlayerCast();
                Stun = .28f;
                KnockTime = .14f;
                KnockVelocity = (Player - source).Normalized * 3;
            }

            if (Hp <= 0)
            {
                Lost = true;
                PlayerHitFlash = 0;
                Events.Add(new ArenaEvent(ArenaSignal.Lost, Player));
            }
        }

        // Tổng quan: Xử lý sát thương khi người chơi tiếp xúc liên tục với quái.
        // Luồng xử lý: Nếu đang lướt hoặc còn thời gian miễn tiếp xúc, game xóa thời gian chạm tích lũy. Nếu không có quái còn sống gây sát thương tiếp xúc ở gần, game cũng xóa thời gian đó. Khi chạm đủ 0,14 giây, người chơi nhận đòn và có 0,75 giây trước khi xét tiếp xúc lại.
        // Gọi Distance trong ArenaTypes.cs.
        void AdvanceContact(float dt)
        {
            if (DashTime > 0 || contactGrace > 0)
            {
                contactPressure = 0;
                return;
            }

            var touching = Foes.FirstOrDefault(e => e.Hp > 0 && e.ContactDamage > 0 && V2.Distance(Player, e.Position) <= PlayerRadius + e.Radius + .08f);
            if (touching == null)
            {
                contactPressure = 0;
                return;
            }

            contactPressure += dt;
            if (contactPressure < .14f)
                return;
            contactPressure = 0;
            contactGrace = .75f;
            HitPlayer(touching.ContactDamage, touching.Position, true);
        }
    }
}
