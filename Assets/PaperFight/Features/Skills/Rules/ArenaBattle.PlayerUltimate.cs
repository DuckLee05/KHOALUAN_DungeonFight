// ============================================================================
// CHỨC NĂNG: ULTI TENFOLD SHADOW CỦA PLAYER
// ============================================================================
using System;

namespace PaperFight.Realtime
{
    public sealed class ShadowPass
    {
        public V2 From, To, Direction;
        public float StartedAt;
    }

    public sealed partial class ArenaBattle
    {
        // ---------------- DỮ LIỆU ----------------
        public const float ShadowDuration = 1.5f, ShadowPassDuration = .071f;
        const float ShadowFirstPass = .012f;
        public bool PlayerUltimateWindingUp => PlayerUltimateActive && ShadowAge < UltimateWindup;
        public bool PlayerUltimateActive => shadowSkill != null && !Lost;
        public bool HasUltimateMotion => HasPulsedUltimateMotion || PlayerUltimateActive;
        public float ShadowAge { get; private set; }
        public ShadowPass CurrentShadowPass { get; private set; }
        Skill shadowSkill;
        V2 shadowOrigin, shadowAim, shadowCenter;
        int shadowCount;
        bool shadowCallsStorm;

        // Tổng quan: Khóa player tại điểm thi triển và lấy vùng quanh điểm đó. Hướng nhìn chỉ quyết định hướng lượt phi đầu.
        bool UsePlayerUltimate()
        {
            if (!UltimateReady || ExitedDoor.HasValue || Stun > 0 || DashTime > 0)
                return false;
            UltimateCharge = ShadowAge = 0;
            shadowCount = 0;
            CurrentShadowPass = null;
            shadowSkill = Skills.Get(UltimateId);
            shadowOrigin = Player;
            shadowAim = MoveInput.LengthSquared > .001f ? MoveInput.Normalized :
                ManualAim.LengthSquared > .001f ? ManualAim.Normalized : Facing;
            var floor = PlayerFootprint.Center;
            shadowCenter = floor;
            CancelPlayerCast(reportInterrupt: false);
            comboRuns.Clear();
            InterruptThousandCuts();
            shadowCallsStorm = StormTime > 0;
            Events.Add(new ArenaEvent(ArenaSignal.UltimateChargeStart, PlayerHurtCenter) { SkillId = shadowSkill.Id });
            return true;
        }

        // Tổng quan: Tung hai mươi đường phi trong 1,5 giây sau khi lấy đà, rồi hiện lại tại điểm xuất phát.
        void AdvancePlayerUltimate(float dt)
        {
            if (!PlayerUltimateActive)
                return;
            ShadowAge += dt;
            float attackAge = ShadowAge - UltimateWindup;
            float gap = ShadowDuration / shadowSkill.Hits;
            while (shadowCount < shadowSkill.Hits && attackAge >= ShadowFirstPass + gap * shadowCount)
                CreateShadowPass(shadowCount++);
            if (attackAge < ShadowDuration - .00001f)
                return;
            Player = shadowOrigin;
            shadowSkill = null;
            StartUltimateProtection();
            CurrentShadowPass = null;
        }

        // Tổng quan: Vẽ đường phi lệch tâm trong vòng tròn, rồi đánh tất cả quái trong vòng đó.
        // Gọi Rotate trong ArenaBattle.BossAttacks.cs, SpecialLanding trong ArenaBattle.SpecialCards.cs
        // và DamageFoe trong ArenaBattle.Hits.cs.
        void CreateShadowPass(int index)
        {
            var direction = Rotate(shadowAim, index * 2.399963f);
            float radius = shadowSkill.Reach;
            // Dùng dây cung có độ lệch khác nhau để bóng phi không luôn cắt qua vị trí player.
            float offset = (((index * 7 + 4) % 19) - 9) * (radius * .075f);
            float halfChord = (float)Math.Sqrt(radius * radius - offset * offset);
            var side = new V2(-direction.Y, direction.X);
            var midpoint = SpecialLanding(shadowCenter, shadowCenter + side * offset, .15f);
            var from = SpecialLanding(midpoint, midpoint - direction * halfChord, .15f);
            var to = SpecialLanding(midpoint, midpoint + direction * halfChord, .15f);
            CurrentShadowPass = new ShadowPass
            {
                From = from, To = to, Direction = direction,
                StartedAt = UltimateWindup + ShadowFirstPass + (ShadowDuration / shadowSkill.Hits) * index
            };
            // Mỗi đường phi gây sát thương có một đợt sét theo hướng bay.
            if (shadowCallsStorm)
                QueueStormStrike(shadowCenter, direction);
            int damage = DamageAmount(shadowSkill);
            foreach (var foe in Foes)
            {
                if (foe.Hp <= 0 || foe.BossHidden)
                    continue;
                var footprint = foe.Footprint;
                float reach = radius + footprint.HalfWidth;
                if ((footprint.Center - shadowCenter).LengthSquared <= reach * reach)
                    DamageFoe(foe, damage, true, 0, direction);
            }
            Events.Add(new ArenaEvent(ArenaSignal.AttackSound, shadowCenter) { SkillId = shadowSkill.Id, Friendly = true });
        }
    }
}
