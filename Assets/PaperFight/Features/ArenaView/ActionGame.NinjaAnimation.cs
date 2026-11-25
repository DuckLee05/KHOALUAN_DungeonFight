// ============================================================================
// CHỨC NĂNG: HOẠT ẢNH CHIBI ÁO CHOÀNG TRONG TRẬN
// ============================================================================
using PaperFight.Realtime;
using UnityEngine;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {
        // ---------------- NHỊP HOẠT ẢNH VÀ ĐỘ CAO ----------------
        const float IdleFramesPerSecond = 10f, GlideFramesPerSecond = 13f;
        float ninjaClothPhase, ninjaHoverPhase, ninjaGlideBlend, ninjaHover;
        ArenaBattle animatedBattle;

        // Tổng quan: Dùng vòng áo bay khi đứng yên, đi hoặc tấn công.
        // Lướt và ngả có hình riêng. Vòng idle không đổi góc đầu.
        int NinjaFrame(bool moving, bool attacking, bool dashing, bool fallen)
        {
            if (fallen) return NinjaSprites.Fallen;
            if (dashing) return NinjaSprites.Dash;
            int cloth = Mathf.FloorToInt(ninjaClothPhase) % NinjaSprites.ClothCount;
            return (moving || attacking ? NinjaSprites.Glide : NinjaSprites.Idle) + cloth;
        }

        // ---------------- HIỂN THỊ ----------------
        // Tổng quan: Đưa thân áo choàng lên xuống mà không thay vị trí thật.
        // Luồng xử lý: Đi thì nhấp nhô rõ hơn đứng yên. Khi đánh dùng cùng khung với lúc đi; nhịp áo tiếp tục chạy.
        // Gọi LatestBladeEffect trong ActionGame.WeaponAnimation.cs và Apply trong NinjaSprites.cs.
        void RenderNinjaBody(V2 restFacing)
        {
            if (animatedBattle != battle)
            {
                animatedBattle = battle;
                ninjaClothPhase = ninjaHoverPhase = ninjaGlideBlend = 0;
            }

            var strike = LatestBladeEffect();
            bool dash = battle.DashTime > 0;
            bool fallen = battle.Stun > 0 || battle.Lost;
            bool moving = battle.MoveInput.LengthSquared > .01f;
            float dt = Mathf.Max(0, playerDelta);
            var face = dash ? battle.DashHeading : strike != null ? strike.Hit.Direction : restFacing;
            if (Mathf.Abs(face.X) > .01f)
                heroFacingLeft = face.X < 0;

            ninjaGlideBlend = Mathf.MoveTowards(ninjaGlideBlend, moving ? 1 : 0, 7 * dt);
            ninjaClothPhase = Mathf.Repeat(ninjaClothPhase + dt *
                Mathf.Lerp(IdleFramesPerSecond, GlideFramesPerSecond, ninjaGlideBlend), NinjaSprites.ClothCount);
            ninjaHoverPhase = Mathf.Repeat(ninjaHoverPhase + dt *
                Mathf.Lerp(3.8f, 6.8f, ninjaGlideBlend), 2 * Mathf.PI);
            ninjaHover = fallen || dash ? 0 : Mathf.Lerp(3.5f, 6.5f, ninjaGlideBlend) +
                Mathf.Sin(ninjaHoverPhase) * Mathf.Lerp(1.8f, 4.4f, ninjaGlideBlend);

            bool attacking = strike != null || battle.RunningCastCount > 0 || battle.HasPulsedUltimateMotion;
            int frame = NinjaFrame(moving, attacking, dash, fallen);
            NinjaSprites.Apply(hero, frame, heroFacingLeft);
            Place(hero.rectTransform, ScreenPoint(battle.Player) - new Vector2(0, ninjaHover));
            hero.enabled = true;
            float dashProgress = dash ? Mathf.Clamp01(1 - battle.DashTime / ArenaBattle.DashDuration) : 0;
            hero.color = new Color(1, 1, 1, 1 - .82f * Mathf.Sin(Mathf.PI * dashProgress));
            if (heroShadow)
                heroShadow.enabled = true;
        }
    }
}