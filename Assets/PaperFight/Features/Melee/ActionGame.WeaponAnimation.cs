// ============================================================================
// CHỨC NĂNG: HƯỚNG NGƯỜI CHƠI VÀ TƯ THẾ SONG ĐAO
// ============================================================================
using System.Collections;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {
        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        const float BladeReturnTime = .085f;
        float bladeFloatPhase, bladeFloatMovement;

        // ---------------- HƯỚNG HIỂN THỊ ----------------
        // Tổng quan: Chọn hướng hiển thị của thân và thanh đao còn rảnh.
        // Luồng xử lý: Ưu tiên hướng lướt, hướng chiêu cuối hoặc hướng nhát chém. Sau đó mới ưu tiên hướng đi và cuối cùng là chuột.
        // Hướng này không ghi đè hướng đòn do ArenaBattle.Movement.cs chọn.
        V2 PlayerDisplayFacing()
        {
            if (battle.DashTime > 0)
                return battle.DashHeading;
            if (battle.HasPulsedUltimateMotion)
                return battle.PulsedUltimateFacing;
            var strike = LatestBladeEffect();
            if (strike != null)
                return strike.Hit.Direction;
            if (battle.MoveInput.LengthSquared > .01f)
                return battle.MoveInput.Normalized;
            return battle.ManualAim.LengthSquared > .01f ? battle.ManualAim.Normalized : battle.Facing;
        }

        // Tổng quan: Lấy nhát mới nhất còn đang diễn ra, theo cả hai tay hoặc một tay.
        DualBladeEffect LatestBladeEffect(int hand = -1)
        {
            if (battle.DashTime > 0)
                return null;
            for (int i = battle.DualEffects.Count - 1; i >= 0; i--)
            {
                var effect = battle.DualEffects[i];
                if (!effect.Detached && effect.Age < effect.Skill.Stroke + BladeReturnTime &&
                    (hand < 0 || effect.Draws(hand)))
                    return effect;
            }
            return null;
        }

        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Tạo hình một thanh đao có điểm xoay ở chuôi.
        // Gọi Panel trong UiFactory.cs và ById trong RealtimeAssets.cs.
        Image CreatePlayerBlade(string label, Transform layer)
        {
            var blade = UiFactory.Panel(label, layer, 0, 0, DualBladeEffect.BladeWidth, DualBladeEffect.BladeHeight, Color.white);
            blade.sprite = RealtimeAssets.ById("weapon.dual-blade");
            blade.rectTransform.pivot = new Vector2(.18f, .5f);
            blade.preserveAspect = true;
            blade.raycastTarget = false;
            return blade;
        }

        // Tổng quan: Cho hai đao lơ lửng sau hông và cập nhật tay đang ra đòn.
        // Luồng xử lý: Khi player đi, nhịp nhấp nhô tăng dần cả tốc độ lẫn độ cao.
        // Hai đao lệch nhịp để mỗi thanh có chuyển động riêng.
        void RenderPlayerBlades(V2 facing)
        {
            float moving = battle.MoveInput.LengthSquared > .01f ? 1 : 0;
            bladeFloatMovement = Mathf.MoveTowards(bladeFloatMovement, moving, playerDelta * 8);
            bladeFloatPhase = Mathf.Repeat(bladeFloatPhase + playerDelta *
                Mathf.Lerp(3.2f, 7.8f, bladeFloatMovement), 2 * Mathf.PI);
            PlacePlayerBlade(heroWeapon, facing, 0);
            PlacePlayerBlade(heroOffhandWeapon, facing, 1);
        }

        // Tổng quan: Rút đao từ hông, chém theo hướng đánh rồi đưa về hông.
        // Luồng xử lý: Nội suy nhanh từ tư thế đeo đến tư thế đánh; khi vệt chém
        // kết thúc, nội suy ngược về vị trí đeo hiện tại. Phần này chỉ đổi hình.
        // Gọi Pose trong DualBladeEffect.cs và ScreenPoint, Place trong ActionGame.WorldViewTools.cs.
        void PlacePlayerBlade(Image blade, V2 facing, int hand)
        {
            if (!blade)
                return;
            blade.enabled = battle.DashTime <= 0 && !battle.Lost;
            if (!blade.enabled)
                return;
            // Đảo theo chiều ngang của thế đứng để cạnh sắc luôn hướng xuống.
            bool pointsLeft = facing.X > .01f || (Mathf.Abs(facing.X) <= .01f && !heroFacingLeft);
            blade.rectTransform.localScale = new Vector3(1, pointsLeft ? -1 : 1, 1);
            float side = hand == 0 ? 1 : -1;
            float bob = Mathf.Sin(bladeFloatPhase + hand * 1.9f);
            float lift = bob * Mathf.Lerp(2.2f, 6.6f, bladeFloatMovement);
            var hip = ScreenPoint(battle.Player) + new Vector2(-facing.X * (39 + side * 5) + facing.Y * side * 21,
                (hand == 0 ? -37 : -57) - facing.Y * 24 + lift - ninjaHover);
            float restAngle = -Mathf.Atan2(-facing.Y, -facing.X) * Mathf.Rad2Deg + side * 8 + bob * 3;
            var effect = LatestBladeEffect(hand);
            if (effect == null)
            {
                Place(blade.rectTransform, hip);
                blade.rectTransform.localRotation = Quaternion.Euler(0, 0, restAngle);
                return;
            }

            float age = effect.Age;
            var pose = DualBladeGeometry.Pose(effect, Mathf.Max(0, age - DualBladeEffect.BladeDrawTime) *
                effect.Skill.Stroke / Mathf.Max(.01f, effect.Skill.Stroke - DualBladeEffect.BladeDrawTime), hand);
            var position = ScreenPoint(battle.PlayerHurtCenter + pose.Hilt);
            float attackAngle = -Mathf.Atan2(pose.Direction.Y, pose.Direction.X) * Mathf.Rad2Deg;
            float blend = age < DualBladeEffect.BladeDrawTime ? age / DualBladeEffect.BladeDrawTime :
                age < effect.Skill.Stroke ? 1 : 1 - (age - effect.Skill.Stroke) / BladeReturnTime;
            blend = Mathf.SmoothStep(0, 1, blend);
            Place(blade.rectTransform, Vector2.Lerp(hip, position, blend));
            blade.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.LerpAngle(restAngle, attackAngle, blend));
        }

        // Tổng quan: Hiện vệt báo động tác của quái khi nó vung đòn.
        // Gọi Stroke và ScreenPoint trong ActionGame.WorldViewTools.cs.
        IEnumerator ShowEnemySwing(ArenaEvent hit)
        {
            var shown = battle;
            var blade = UiFactory.Panel("Enemy slash", arenaFx, 0, 0, 4, 4, Red);
            blade.raycastTarget = false;
            var origin = ScreenPoint(hit.Position);
            float angle = Mathf.Atan2(hit.Direction.Y, hit.Direction.X);
            for (float age = 0; blade && shown == battle && age < hit.Duration; age += worldDelta)
            {
                float progress = Mathf.Clamp01(age / Mathf.Max(.01f, hit.Duration));
                float turn = hit.Shape == SkillShape.Thrust ? angle : angle + (progress - .5f) * hit.Arc * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                Stroke(blade, origin + direction * 20, origin + direction * (hit.Reach * Unit), 7);
                blade.color = new Color(Red.r, Red.g, Red.b, 1 - progress);
                yield return null;
            }
            if (blade)
                Destroy(blade.gameObject);
        }

        // Tổng quan: Vẽ hai nét xanh lóe tại chỗ mũi tên hoặc đạn bị chém vỡ.
        // Gọi Stroke và ScreenPoint trong ActionGame.WorldViewTools.cs.
        IEnumerator ShowProjectileCut(ArenaEvent hit)
        {
            var shown = battle;
            var point = ScreenPoint(hit.Position);
            var a = UiFactory.Panel("Cut projectile spark A", arenaFx, 0, 0, 1, 1, BladeEnergyGraphic.Tint);
            var b = UiFactory.Panel("Cut projectile spark B", arenaFx, 0, 0, 1, 1, BladeEnergyGraphic.Tint);
            a.raycastTarget = b.raycastTarget = false;
            for (float age = 0; a && b && shown == battle && age < .17f; age += Time.unscaledDeltaTime)
            {
                float length = Mathf.Lerp(14, 27, age / .17f);
                var x = new Vector2(length, length * .54f);
                var y = new Vector2(length * .8f, -length * .65f);
                Stroke(a, point - x, point + x, 3);
                Stroke(b, point - y, point + y, 3);
                var tint = BladeEnergyGraphic.Tint;
                tint.a = 1 - age / .17f;
                a.color = b.color = tint;
                yield return null;
            }
            if (a) Destroy(a.gameObject);
            if (b) Destroy(b.gameObject);
        }
    }
}
