// ============================================================================
// CHỨC NĂNG: ĐIỀU HÀNH CÁC LÁ BÀI ĐẶC BIỆT
// ============================================================================
using System;
using System.Collections.Generic;

namespace PaperFight.Realtime
{
    public enum SpecialCardEffectKind { Lightning, Shuriken, Bomb, Blast, RapidCut, BladeRain }

    public sealed class SpecialCardEffect
    {
        public int Id, Damage;
        public SpecialCardEffectKind Kind;
        public V2 From, Point, Aim;
        public float Age, Duration, Radius;
        public float GroundScale = 1;
        public bool Applied;
        public V2? StormOrigin;
        internal HashSet<Foe> Struck;
    }

    public sealed partial class ArenaBattle
    {
        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public readonly List<SpecialCardEffect> SpecialEffects = new List<SpecialCardEffect>();
        int nextSpecialEffect;

        // ---------------- KÍCH HOẠT ----------------
        // Tổng quan: Chuyển lá được bấm sang đúng hành vi và giữ hướng tại lúc tung.
        // Gọi UpdateAim trong ArenaBattle.Movement.cs và DamageAmount trong ArenaBattle.SkillProgress.cs.
        void UseSpecialCard(Skill skill)
        {
            if (skill.Id == PlayerSkills.StormId)
            {
                StormTime = StormDuration;
                return;
            }

            UpdateAim(skill.Reach);
            int damage = DamageAmount(skill);
            if (skill.Id == PlayerSkills.ShurikenId)
                LaunchShuriken(damage, Facing);
            else if (skill.Id == PlayerSkills.BombId)
                LaunchBombs(skill, damage, Facing);
            else if (skill.Id == PlayerSkills.ThousandCutsId)
                LaunchThousandCuts(skill, damage, Facing);
            else if (skill.Id == PlayerSkills.BladeRainId)
                LaunchBladeRain(skill, damage, Facing);
        }

        // Tổng quan: Cập nhật thời gian kể từ khi bấm bài và dọn hiệu ứng đã hết.
        // Luồng xử lý: Bài đặc biệt dùng đồng hồ player, tương tự đòn và chiêu boss.
        void AdvanceSpecialCards(float dt)
        {
            StormTime = Math.Max(0, StormTime - dt);
            for (int i = SpecialEffects.Count - 1; i >= 0; i--)
            {
                var effect = SpecialEffects[i];
                float before = effect.Age;
                effect.Age += dt;
                switch (effect.Kind)
                {
                    case SpecialCardEffectKind.Lightning when before < 0 && effect.Age >= 0:
                        HitSpecialArea(effect, effect.Point, effect.Point);
                        break;
                    case SpecialCardEffectKind.RapidCut when !effect.Applied && effect.Age >= 0:
                        effect.Applied = true;
                        Events.Add(new ArenaEvent(ArenaSignal.AttackSound, effect.Point)
                        {
                            Friendly = true, SkillId = PlayerSkills.ThousandCutsId
                        });
                        StrikeStormForSpecialHit(effect);
                        HitSpecialArea(effect, effect.From, effect.Point);
                        break;
                    case SpecialCardEffectKind.BladeRain when !effect.Applied && effect.Age >= BladeRainImpactTime:
                        effect.Applied = true;
                        HitSpecialArea(effect, effect.Point, effect.Point);
                        break;
                    case SpecialCardEffectKind.Shuriken:
                        AdvanceShuriken(effect, dt);
                        break;
                    case SpecialCardEffectKind.Bomb:
                        if (effect.Age >= effect.Duration)
                            DetonateBomb(effect);
                        break;
                }
                if (effect.Age >= effect.Duration)
                    SpecialEffects.RemoveAt(i);
            }
        }

        // ---------------- DÙNG CHUNG GIỮA SÉT, PHI TIÊU VÀ BOM ----------------
        // Tổng quan: Đo từ tâm hiệu ứng hoặc đoạn vừa đi, trừ máu mỗi quái tối đa một lần.
        // Gọi Circle trong ProjectileCollision.cs, ClearLine trong ArenaBattle.Collision.cs,
        // DamageFoe trong ArenaBattle.Hits.cs.
        void HitSpecialArea(SpecialCardEffect effect, V2 from, V2 to, bool ultimate = false)
        {
            foreach (var foe in Foes)
            {
                if (foe.Hp <= 0 || foe.BossHidden || effect.Struck.Contains(foe) ||
                    ProjectileCollision.Circle(from, to, foe.Footprint.Center, effect.Radius + foe.Footprint.HalfWidth) > 1 ||
                    !ClearLine(to, foe.Footprint.Center))
                    continue;
                effect.Struck.Add(foe);
                DamageFoe(foe, effect.Damage, ultimate, 1, effect.Aim);
                if (effect.Kind == SpecialCardEffectKind.Shuriken && !foe.IsBoss && !foe.Unstoppable)
                {
                    foe.Stun = Math.Max(foe.Stun, .28f);
                    if (foe.Winding)
                    {
                        foe.Winding = false;
                        foe.Clock = foe.Recovery;
                    }
                }
            }
        }

        // Tổng quan: Giữ điểm đến trước bức tường đầu tiên dọc hướng được chọn.
        // Gọi ProjectileWallContact trong ArenaBattle.Collision.cs.
        V2 SpecialLanding(V2 from, V2 to, float radius)
        {
            float wall = ProjectileWallContact(from, to, radius);
            return wall > 1 ? to : from + (to - from) * Math.Max(0, wall - .025f);
        }

        // Tổng quan: Cấp một hiệu ứng để phần chiến đấu và phần nhìn dùng chung tọa độ.
        SpecialCardEffect NewSpecialEffect(SpecialCardEffectKind kind, V2 from, V2 point, V2 aim,
            float duration, float radius, int damage)
        {
            var effect = new SpecialCardEffect
            {
                Id = ++nextSpecialEffect, Kind = kind, From = from, Point = point, Aim = aim,
                Duration = duration, Radius = radius, Damage = damage, Struck = new HashSet<Foe>()
            };
            SpecialEffects.Add(effect);
            return effect;
        }

        // ============================================================================
        // CHỨC NĂNG: PHI TIÊU GIÓ
        // ============================================================================
        // Tổng quan: Thả phi tiêu từ phía trước player với bán kính quét rộng. Phi tiêu tồn tại tới khi gặp tường.
        void LaunchShuriken(int damage, V2 aim)
        {
            var from = PlayerFootprint.Center;
            var start = SpecialLanding(from, from + aim * .36f, .15f);
            NewSpecialEffect(SpecialCardEffectKind.Shuriken, start, start, aim, float.PositiveInfinity, .60f, damage);
        }

        // Tổng quan: Quét cả đoạn phi tiêu vừa đi để bắt cả quái đã bị bay xuyên qua.
        void AdvanceShuriken(SpecialCardEffect effect, float dt)
        {
            var before = effect.Point;
            var next = before + effect.Aim * (6.3f * dt);
            effect.Point = SpecialLanding(before, next, .16f);
            HitSpecialArea(effect, before, effect.Point);
            if ((next - effect.Point).LengthSquared > .00001f)
                effect.Duration = effect.Age;
        }

        // ============================================================================
        // CHỨC NĂNG: BA BOM MỰC
        // ============================================================================
        // Tổng quan: Ném ba viên tách trái, giữa, phải theo hướng bấm bài.
        // Gọi Rotate trong ArenaBattle.BossAttacks.cs.
        void LaunchBombs(Skill skill, int damage, V2 aim)
        {
            var from = PlayerFootprint.Center;
            for (int lane = -1; lane <= 1; lane++)
            {
                var heading = Rotate(aim, lane * .39f);
                var target = SpecialLanding(from, from + heading * (skill.Reach * .61f - Math.Abs(lane) * .39f), .16f);
                NewSpecialEffect(SpecialCardEffectKind.Bomb, from, target, heading, .40f + (lane + 1) * .12f, 1.22f, damage);
            }
        }

        // Tổng quan: Mỗi quả chạm sàn phát tiếng riêng, gây sát thương một lần rồi hiện hoạt ảnh nổ.
        void DetonateBomb(SpecialCardEffect effect)
        {
            Events.Add(new ArenaEvent(ArenaSignal.BombBlast, effect.Point));
            HitSpecialArea(effect, effect.Point, effect.Point);
            NewSpecialEffect(SpecialCardEffectKind.Blast, effect.Point, effect.Point, effect.Aim, .47f, effect.Radius, 0);
        }
    }
}
