// ============================================================================
// CHỨC NĂNG: THỜI GIAN VỆT SONG ĐAO
// ============================================================================
using System;
using System.Collections.Generic;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {
        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public readonly List<DualBladeEffect> DualEffects = new List<DualBladeEffect>();
        int nextDualEffect, playerGestureSequence;

        // Tổng quan: Lấy tay của nhát kế tiếp, luân phiên trái rồi phải.
        int NextPlayerAttackHand() => playerGestureSequence++ & 1;

        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Thêm vệt cho từng nhát và gọi một đợt sét mỗi nhát nếu có buff lúc bắt đầu chiêu.
        // Gọi QueueStormStrike trong ArenaBattle.SpecialCards.cs.
        void AddDualEffect(Cast cast, ArenaEvent stroke)
        {
            if (cast.CallsStorm)
                QueueStormStrike(PlayerFootprint.Center, stroke.Direction, cast.Skill.Reach + (DualRush.IsSkill(cast.Skill) ? cast.Skill.Advance : 0));
            DualEffects.Add(new DualBladeEffect(++nextDualEffect, cast.Skill, stroke, PlayerHurtCenter, NextPlayerAttackHand())
            {
                PlaybackSpeed = cast.PlaybackSpeed
            });
        }

        // Tổng quan: Tiến thời gian, giữ vệt chém theo player cả lúc đang tan và bỏ vệt đã tan.
        void AdvanceDualEffects(float dt)
        {
            for (int i = DualEffects.Count - 1; i >= 0; i--)
            {
                var effect = DualEffects[i];
                effect.Age += dt * effect.PlaybackSpeed;
                if (effect.Age >= effect.VisibleUntil)
                {
                    if (effect.HasCuttingTrail && effect.StruckFoes.Count == 0 && !Finished)
                        Events.Add(new ArenaEvent(ArenaSignal.Miss, Player));
                    DualEffects.RemoveAt(i);
                    continue;
                }
                if (!effect.Detached && (effect.Skill.Shape != SkillShape.Thrust || effect.Age < effect.Skill.Stroke))
                    effect.Origin = PlayerHurtCenter;
            }
        }

        // Tổng quan: Xét trúng bằng hình cuối của bước mô phỏng, sau khi cả player và quái đã di chuyển.
        void ResolveBladeTrailHits()
        {
            foreach (var effect in DualEffects)
                if (effect.HasCuttingTrail && !effect.Detached)
                    HitFoesAlongBladeTrail(effect);
        }

        // Tổng quan: Gây sát thương từ tâm player đến mép ngoài của phần cung đã quét.
        // Luồng xử lý: Bỏ quái đã trúng nhát này, quái ẩn và quái sau tường. Một nhát
        // xoay có hai dải nhưng dùng chung danh sách đã trúng. Nhát tiếp theo có danh sách riêng.
        // Gọi Geometry trong DualBladeEffect.cs, ClearLine trong ArenaBattle.Collision.cs,
        // DamageAmount trong ArenaBattle.SkillProgress.cs và DamageFoe trong ArenaBattle.Hits.cs.
        void HitFoesAlongBladeTrail(DualBladeEffect effect)
        {
            var trail = effect.Geometry();
            if (trail.Count == 0)
                return;
            var skill = effect.Skill;
            foreach (var foe in Foes)
            {
                if (foe.Hp <= 0 || foe.BossHidden || effect.StruckFoes.Contains(foe) ||
                    !BladeTrailTouches(trail, foe.HurtCenter, foe.HurtRadius, effect.Origin) ||
                    !ClearLine(PlayerFootprint.Center, foe.Footprint.Center))
                    continue;
                effect.StruckFoes.Add(foe);
                var contact = foe.HurtCenter - (foe.HurtCenter - effect.Origin).Normalized * Math.Min(.16f, foe.HurtRadius);
                DamageFoe(foe, DamageAmount(skill), skill.Ultimate, skill.ChargeBonus, effect.Hit.Direction, skill, contact);
            }
        }

        // Tổng quan: Kiểm tra vùng chạm của đòn chém và vùng cắt đạn.
        // Luồng xử lý: Thân quái còn được tính trong phần nối từ tâm đến mép ngoài của cung.
        // Phần cắt đạn trong ArenaBattle.ProjectileCut.cs chỉ tính các mảnh vệt đang vẽ.
        static bool BladeTrailTouches(IReadOnlyList<BladeTrailQuad> trail, V2 center, float radius, V2? fillFrom = null)
        {
            float radiusSquared = radius * radius;
            for (int i = 0; i < trail.Count; i++)
            {
                var q = trail[i];
                if (TriangleTouches(q.A, q.B, q.C) || TriangleTouches(q.A, q.C, q.D) ||
                    (fillFrom.HasValue && TriangleTouches(fillFrom.Value, q.C, q.D)))
                    return true;
            }
            return false;

            bool TriangleTouches(V2 a, V2 b, V2 c)
            {
                if (Math.Abs(Cross(b - a, c - a)) > .000001f)
                {
                    float ab = Cross(b - a, center - a);
                    float bc = Cross(c - b, center - b);
                    float ca = Cross(a - c, center - c);
                    if ((ab >= 0 && bc >= 0 && ca >= 0) || (ab <= 0 && bc <= 0 && ca <= 0))
                        return true;
                }
                return EdgeTouches(a, b) || EdgeTouches(b, c) || EdgeTouches(c, a);
            }

            bool EdgeTouches(V2 a, V2 b)
            {
                var edge = b - a;
                float along = V2.Dot(center - a, edge) / Math.Max(.000001f, edge.LengthSquared);
                var closest = a + edge * Math.Max(0, Math.Min(1, along));
                return (center - closest).LengthSquared <= radiusSquared;
            }

            static float Cross(V2 a, V2 b) => a.X * b.Y - a.Y * b.X;
        }

        // Tổng quan: Dọn vệt chém khi lướt hoặc bị ngắt để không để lại dư ảnh.
        // Luồng xử lý: Vệt phi giữ cách kết thúc cũ; các vệt chém được xóa ngay.
        void DetachDualEffects()
        {
            DualEffects.RemoveAll(effect => effect.Skill.Shape != SkillShape.Thrust);
            foreach (var effect in DualEffects)
                effect.Detached = true;
        }
    }
}
