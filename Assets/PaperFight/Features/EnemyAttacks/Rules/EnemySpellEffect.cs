// ============================================================================
// CHỨC NĂNG: VÙNG TẤN CÔNG VÀ ĐẠN CỦA QUÁI
// ============================================================================

using System;
using System.Collections.Generic;

namespace PaperFight.Realtime
{

    // === EnemySpellKind ===
    public enum EnemySpellKind
    {
        Beam = 0,
        GroundBurst = 1,
        ShockRing = 2,
        Pounce = 3,
        GroundCracks = 4,
        Vanish = 5,
        FlightTrail = 6,
        FlightCue = 7,
        SpawnImpact = 8,
        FlightNose = 11
    }


    // === EnemySpellEffect ===
    public sealed class EnemySpellEffect
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public int Id, Damage;

        public EnemyKind Owner;

        public Foe Caster;

        public EnemySpellKind Kind;

        public HashSet<Foe> Hit;

        public V2 Origin, Aim, SourceFloor;

        public float Reach, Width, InnerRadius, Muzzle, Age, Arc, GroundOffset, Lifetime = .45f;

        public bool PlayerHit, Friendly;
    }


    // === ArenaBattle ===
    public sealed partial class ArenaBattle
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public readonly List<EnemySpellEffect> EnemySpells = new List<EnemySpellEffect>();

        int nextEnemySpell;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Cập nhật hiệu ứng đòn, xét trúng cho vòng xung kích và lượt lao, rồi xóa hiệu ứng hết thời gian.
        // Luồng xử lý: Game tăng thời gian theo phía dùng chiêu. Vòng xung kích mở rộng và xét người chơi hoặc quái tùy phía sử dụng; lượt lao của người chơi xét quái trên đoạn vừa bay. Mỗi mục tiêu chỉ bị cùng hiệu ứng xét trúng một lần và đường đánh phải thông thoáng; người chơi đang lướt không bị vòng của địch đánh trúng ở bước này. Hết thời gian tồn tại thì hiệu ứng bị xóa.
        // Gọi ClearLine trong ArenaBattle.Collision.cs.
        // Gọi DamageArea, Contains trong DamageArea.cs.
        // Gọi Circle trong ProjectileCollision.cs.
        // Gọi DamageFoe trong ArenaBattle.Hits.cs.
        // Gọi HitPlayer trong ArenaBattle.PlayerDamage.cs.
        // Gọi V2 trong ArenaTypes.cs.
        void AdvanceEnemySpells(float worldDt, float playerDt)
        {
            for (int i = EnemySpells.Count - 1; i >= 0; i--)
            {
                var e = EnemySpells[i];
                float previousAge = e.Age;
                e.Age += e.Friendly ? playerDt : worldDt;
                if ((e.Kind == EnemySpellKind.ShockRing) && e.Age <= .55f)
                {
                    float progress = Math.Min(1, e.Age / .38f);
                    var area = new DamageArea(e.Origin, e.Aim, e.Kind == EnemySpellKind.ShockRing ? SkillShape.Ring : SkillShape.Thrust, e.Reach * progress, 360, !e.Friendly)
                    {
                        HalfWidth = e.Width
                    };
                    var floor = e.Origin + new V2(0, e.GroundOffset);
                    if (e.Friendly)
                    {
                        foreach (var foe in Foes)
                            if (foe.Hp > 0 && !e.Hit.Contains(foe) && area.Contains(foe.HurtCenter, foe.HurtRadius) && ClearLine(floor, foe.Footprint.Center))
                            {
                                e.Hit.Add(foe);
                                DamageFoe(foe, e.Damage, true, 0, e.Aim);
                            }
                    }
                    else if (!e.PlayerHit && DashTime <= 0 && area.Contains(PlayerHurtCenter, PlayerHurtRadius) && ClearLine(floor, PlayerFootprint.Center))
                    {
                        e.PlayerHit = true;
                        HitPlayer(e.Damage, e.Origin, true);
                    }
                }

                if (e.Friendly && e.Kind == EnemySpellKind.Pounce)
                {
                    var from = e.Origin + e.Aim * e.Reach * Math.Min(1, previousAge / .32f);
                    var to = e.Origin + e.Aim * e.Reach * Math.Min(1, e.Age / .32f);
                    foreach (var foe in Foes)
                        if (foe.Hp > 0 && !e.Hit.Contains(foe) && ProjectileCollision.Circle(from, to, foe.HurtCenter, e.Width + foe.HurtRadius) <= 1 && ClearLine(e.Origin + new V2(0, e.GroundOffset), foe.Footprint.Center))
                        {
                            e.Hit.Add(foe);
                            DamageFoe(foe, e.Damage, true, 0, e.Aim);
                        }
                }

                if (e.Age >= e.Lifetime)
                    EnemySpells.RemoveAt(i);
            }
        }

        // Tổng quan: Tạo hiệu ứng đòn của quái từ vùng đánh đã xác định.
        // Luồng xử lý: Game ghi loại quái, loại hiệu ứng, vị trí, hướng, kích thước, thời gian và sát thương. Với tia sáng của PrismBeam, game còn đặt khoảng lệch điểm phát tia theo kích thước thân boss.
        void EnemySpell(Foe foe, EnemySpellKind kind, DamageArea area, float lifetime = .45f)
        {
            EnemySpells.Add(new EnemySpellEffect { Id = ++nextEnemySpell, Owner = foe.Kind, Kind = kind, Origin = area.Origin, Aim = area.Direction, Reach = area.Reach, Width = area.HalfWidth, InnerRadius = area.InnerRadius, Lifetime = lifetime, Damage = foe.Damage, SourceFloor = foe.Footprint.Center, GroundOffset = foe.Footprint.Center.Y - foe.HurtCenter.Y, Muzzle = kind == EnemySpellKind.Beam ? (foe.BossSkill == BossAttack.PrismBeam ? foe.HurtRadius * .9f : 0) : 0 });
        }

        // Tổng quan: Xác định vùng tia sáng có tính đến vật cản.
        // Luồng xử lý: Game kiểm tra từ floor theo direction đến hết reach với độ rộng width, rồi giới hạn chiều dài tia ngay trước chỗ chạm đầu tiên. Vùng tia được đặt từ origin theo hướng đã cho.
        // Gọi ProjectileWallContact trong ArenaBattle.Collision.cs.
        // Gọi DamageArea trong DamageArea.cs.
        DamageArea BeamArea(V2 origin, V2 floor, V2 direction, float reach, float width)
        {
            float contact = ProjectileWallContact(floor, floor + direction * reach, width);
            return new DamageArea(origin, direction, SkillShape.Thrust, reach * Math.Max(0, Math.Min(1, contact - .002f)), 0, true)
            {
                HalfWidth = width
            };
        }
    }
}
