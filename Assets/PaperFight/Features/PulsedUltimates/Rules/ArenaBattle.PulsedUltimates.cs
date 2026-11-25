// ============================================================================
// CHỨC NĂNG: SỨC MẠNH BOSS
// ============================================================================

using System;
using System.Collections.Generic;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const float BaseUltimateCharge = 200;
        public string UltimateId { get; private set; }

        // Tổng quan: Cho biết lượng năng lượng cần để dùng chiêu cuối.
        // Luồng xử lý: Nếu chưa trang bị chiêu cuối, mức cần là 200. Nếu đã trang bị, game điều chỉnh mức gốc theo cấp nâng của chiêu đó.
        // Gọi UpgradeLevel trong ArenaBattle.SkillProgress.cs.
        // Gọi UpgradeCooldown, Get trong SkillCatalog.cs.
        public float UltimateChargeRequired => UltimateId == null ? BaseUltimateCharge : Skill.UpgradeCooldown(BaseUltimateCharge, UpgradeLevel(Skills.Get(UltimateId)));

        sealed class PulsedUltimateRun
        {

            // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
            public Skill Skill;

            public V2 Origin, Floor, Aim;

            public float Wait;

            public int Beat;
        }

        public const float UltimateWindup = 1f;
        const float PrismBeamReach = Width + Height + 24f;
        const float PulsedUltimateGap = .45f, PulsedUltimateRecovery = .60f;
        const float BossWindupWorldScale = .04f, BossAttackWorldScale = .09f;
        PulsedUltimateRun pulsedUltimateRun;

        public bool HasPulsedUltimateMotion => pulsedUltimateRun != null && !Lost;
        public bool UltimateReady => !HasUltimateMotion && !Lost && Skills.IsUltimate(UltimateId) && UltimateCharge >= UltimateChargeRequired;
        public V2 PulsedUltimateFacing => pulsedUltimateRun?.Aim ?? Facing;
        public bool PulsedUltimateWindingUp => HasPulsedUltimateMotion && pulsedUltimateRun.Beat == 0;
        public bool UltimateWindingUp => PulsedUltimateWindingUp || PlayerUltimateWindingUp;
        public float UltimateWorldScale => !HasUltimateMotion ? 1 :
            UltimateWindingUp ? BossWindupWorldScale : BossAttackWorldScale;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Nhận lệnh dùng chiêu cuối, khóa hướng và bắt đầu lấy đà.
        // Luồng xử lý: Tiêu năng lượng, dừng chuỗi đòn cũ và giữ player tại chỗ tới hết ba nhịp. Phần hiển thị nhận tín hiệu lấy đà trước nhịp đầu.
        // Gọi CancelPlayerCast trong ArenaBattle.Casting.cs. Hướng được chọn ngay tại AutoPulsedUltimateAim.
        // Gọi ArenaEvent trong ArenaTypes.cs.
        // Gọi Get trong SkillCatalog.cs.
        bool UsePulsedUltimate()
        {
            if (!UltimateReady || ExitedDoor.HasValue || Stun > 0 || DashTime > 0)
                return false;
            UltimateCharge = 0;
            var skill = Skills.Get(UltimateId);
            var aim = AutoPulsedUltimateAim(skill);
            CancelPlayerCast(reportInterrupt: false);
            comboRuns.Clear();
            InterruptThousandCuts();
            pulsedUltimateRun = new PulsedUltimateRun
            {
                Skill = skill, Aim = aim, Wait = UltimateWindup
            };
            Events.Add(new ArenaEvent(ArenaSignal.UltimateChargeStart, PlayerHurtCenter) { SkillId = UltimateId });
            return true;
        }

        // Tổng quan: Chọn quái còn sống gần nhất có đường ngắm thông thoáng.
        // Luồng xử lý: Nếu không có mục tiêu thì dùng hướng di chuyển đang giữ hoặc hướng phải.
        // Gọi ClearLine trong ArenaBattle.Collision.cs.
        V2 AutoPulsedUltimateAim(Skill skill)
        {
            var fallback = MoveInput.LengthSquared > .001f ? MoveInput.Normalized : new V2(1, 0);
            if (skill.Shape == SkillShape.Ring)
                return fallback;
            // Prism Beam xuyên tường nên được phép ưu tiên quái ở sau vật cản.
            bool piercesWalls = skill.Id == "boss_beam";
            float closest = float.PositiveInfinity;
            var aim = fallback;
            foreach (var foe in Foes)
            {
                var offset = foe.HurtCenter - PlayerHurtCenter;
                float distance = offset.LengthSquared;
                if (foe.Hp <= 0 || foe.BossHidden || distance <= .0001f || distance >= closest ||
                    (!piercesWalls && !ClearLine(PlayerFootprint.Center, foe.Footprint.Center)))
                    continue;
                closest = distance;
                aim = offset.Normalized;
            }
            return aim;
        }

        // Tổng quan: Tung từng nhịp theo thời gian thật, kể cả khi quái và đạn đang chuyển động chậm.
        // Luồng xử lý: Sau nhịp cuối, giữ khóa đòn đến khi hiệu ứng còn gây sát thương đã hết.
        void AdvancePulsedUltimates(float dt)
        {
            if (!HasPulsedUltimateMotion)
                return;
            var run = pulsedUltimateRun;
            run.Wait -= dt;
            if (run.Wait > .00001f)
                return;
            if (run.Beat == run.Skill.Hits)
            {
                pulsedUltimateRun = null;
                StartUltimateProtection();
                return;
            }

            run.Origin = PlayerHurtCenter;
            run.Floor = PlayerFootprint.Center;
            // Tìm lại quái gần nhất trước từng nhịp. Chỉ đòn lao cần đường ngắm trống. Đòn vòng không cần nhắm.
            if (run.Skill.Shape != SkillShape.Ring)
                run.Aim = AutoPulsedUltimateAim(run.Skill);
            PulsedUltimateBeat(run);
        }

        // Tổng quan: Chuẩn bị hiệu ứng cho một lượt dùng chiêu cuối của người chơi.
        // Luồng xử lý: Game ghi lại loại hiệu ứng, vị trí, hướng, kích thước, thời gian tồn tại và sát thương theo vùng đánh. Với hiệu ứng lao hoặc vòng xung kích, game còn chuẩn bị chỗ ghi nhớ những quái đã trúng.
        // Gọi DamageAmount trong ArenaBattle.SkillProgress.cs.
        void PulsedUltimateVisual(PulsedUltimateRun run, EnemySpellKind kind, DamageArea area, float life)
        {
            EnemySpells.Add(new EnemySpellEffect { Id = ++nextEnemySpell, Owner = EnemyKind.Boss, Kind = kind, Friendly = true, Origin = area.Origin, Aim = area.Direction, SourceFloor = run.Floor, Reach = area.Reach, Width = area.HalfWidth, Arc = area.Arc, InnerRadius = area.InnerRadius, Lifetime = life, Damage = DamageAmount(run.Skill), GroundOffset = run.Floor.Y - run.Origin.Y, Hit = kind == EnemySpellKind.Pounce || kind == EnemySpellKind.ShockRing ? new HashSet<Foe>() : null });
        }

        // Tổng quan: Gây sát thương cho quái trong vùng đánh của chiêu cuối.
        // Luồng xử lý: Game ghi nhận vùng đánh tồn tại trong 0,10 giây, rồi xét từng quái còn sống. Quái nằm trong vùng kể cả khi bị tường che đối với Prism Beam sẽ nhận sát thương của kỹ năng.
        // Gọi ClearLine trong ArenaBattle.Collision.cs.
        // Gọi Contains trong DamageArea.cs.
        // Gọi DamageFoe trong ArenaBattle.Hits.cs.
        // Gọi DamageAmount trong ArenaBattle.SkillProgress.cs.
        void PulsedUltimateDamage(PulsedUltimateRun run, DamageArea area)
        {
            area.Remaining = .10f;
            DamageAreas.Add(area);
            foreach (var foe in Foes)
            {
                if (foe.Hp <= 0 || !area.Contains(foe.HurtCenter, foe.HurtRadius))
                    continue;
                DamageFoe(foe, DamageAmount(run.Skill), true, 0, run.Aim);
            }
        }

        // Tổng quan: Thực hiện một lượt của chiêu cuối theo chiêu đang dùng.
        // Luồng xử lý: Game ghi nhận âm thanh, tăng số lượt đã thực hiện và đặt thời gian chờ cho nhịp tiếp theo hoặc hồi sau nhịp cuối. Với boss_dive, game tạo hiệu ứng lao theo hướng vừa tìm được; với boss_beam, game tạo tia rồi xét sát thương ngay; các trường hợp còn lại tạo hiệu ứng vòng xung kích mở rộng theo lượt. Hai trường hợp tạo hiệu ứng lao và vòng xung kích kết thúc tại đây, không xét sát thương ngay trong phần này.
        // Gọi Rotate trong ArenaBattle.BossAttacks.cs.
        // Gọi DamageArea trong DamageArea.cs.
        // Gọi BeamArea trong EnemySpellEffect.cs.
        // Gọi ArenaEvent trong ArenaTypes.cs.
        void PulsedUltimateBeat(PulsedUltimateRun run)
        {
            Events.Add(new ArenaEvent(ArenaSignal.UltimatePulse, run.Origin) { SkillId = run.Skill.Id, Friendly = true });
            int beat = run.Beat++;
            run.Wait += run.Beat < run.Skill.Hits ? PulsedUltimateGap : PulsedUltimateRecovery;
            var s = run.Skill;
            var origin = run.Origin;
            DamageArea area;
            switch (s.Id)
            {
                case "boss_dive":
                    area = new DamageArea(origin, run.Aim, SkillShape.Thrust, 9, 0)
                    {
                        HalfWidth = .62f
                    };
                    PulsedUltimateVisual(run, EnemySpellKind.Pounce, area, .42f);
                    return;
                case "boss_beam":
                    // Dùng cùng vùng xuyên tường cho hình tia và sát thương, kéo dài qua khung camera.
                    area = new DamageArea(origin, run.Aim, SkillShape.Thrust, PrismBeamReach, 0) { HalfWidth = .66f };
                    PulsedUltimateVisual(run, EnemySpellKind.Beam, area, .48f);
                    break;
                default:
                    area = new DamageArea(origin, run.Aim, SkillShape.Ring, 2.4f + beat * 1.55f, 360)
                    {
                        InnerRadius = 0
                    };
                    PulsedUltimateVisual(run, EnemySpellKind.ShockRing, area, .65f);
                    return;
            }

            PulsedUltimateDamage(run, area);
        }

        // Tổng quan: Trang bị hoặc bỏ chiêu cuối của người chơi.
        // Luồng xử lý: Nếu id có giá trị nhưng không phải chiêu cuối, game báo lỗi. Nếu hợp lệ, game lưu chiêu được chọn và đưa năng lượng chiêu cuối về 0.
        // Gọi Get trong SkillCatalog.cs.
        public void EquipUltimate(string id)
        {
            if (id != null && !Skills.Get(id).Ultimate)
                throw new ArgumentException("Ultimate required");
            UltimateId = id;
            UltimateCharge = 0;
        }
    }
}
