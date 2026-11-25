// ============================================================================
// CHỨC NĂNG: HIỆN HAI MƯƠI BÓNG PHI CỦA TENFOLD SHADOW
// ============================================================================
using System.Collections.Generic;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {
        RectTransform shadowLayer;
        Image shadowNinja, shadowCore, shadowWake;
        DualRushGraphic shadowRush;
        readonly Image[] shadowRays = new Image[8];
        ShadowPass displayedShadowPass;
        ShadowResidueGraphic shadowResidue;

        // Tổng quan: Lưu đường sét của lượt vừa khép và để nó mờ riêng sau khi player đã rời đi.
        void UpdateShadowResidue(ShadowPass pass)
        {
            if (pass != displayedShadowPass)
            {
                if (displayedShadowPass != null)
                {
                    if (!shadowResidue)
                    {
                        var host = UiFactory.Rect("Tenfold lingering lightning", fxBodyLayer, 0, 0, 1, 1);
                        shadowResidue = host.gameObject.AddComponent<ShadowResidueGraphic>();
                        shadowResidue.raycastTarget = false;
                    }
                    var from = ScreenPoint(displayedShadowPass.From);
                    var to = ScreenPoint(displayedShadowPass.To);
                    shadowResidue.AddTrail(new Vector2(from.x, 46 - from.y), new Vector2(to.x, 46 - to.y), displayedShadowPass.StartedAt);
                }
                displayedShadowPass = pass;
            }

            if (shadowResidue)
                shadowResidue.Advance(playerDelta);
        }

        // Tổng quan: Xóa tàn ảnh của phòng cũ hoặc khi vào Defeat.
        void ResetShadowResidue()
        {
            displayedShadowPass = null;
            if (shadowResidue)
            {
                shadowResidue.gameObject.SetActive(false);
                Destroy(shadowResidue.gameObject);
            }
            shadowResidue = null;
        }

        // Tổng quan: Ẩn thân, bóng chân, đao và mũi tên thật trong lúc hai mươi bóng phi qua.
        // Gọi Apply trong NinjaSprites.cs và ScreenPoint, Place, Stroke trong ActionGame.WorldViewTools.cs.
        void RenderPlayerUltimate()
        {
            bool active = battle.PlayerUltimateActive && !battle.PlayerUltimateWindingUp;
            var pass = battle.CurrentShadowPass;
            UpdateShadowResidue(pass);
            if (active)
            {
                hero.enabled = false;
                if (heroShadow) heroShadow.enabled = false;
                if (heroFlash) heroFlash.enabled = false;
                if (heroWeapon) heroWeapon.enabled = false;
                if (heroOffhandWeapon) heroOffhandWeapon.enabled = false;
                if (playerDirectionGraphic) playerDirectionGraphic.gameObject.SetActive(false);
            }
            if (!active || pass == null)
            {
                if (shadowLayer) shadowLayer.gameObject.SetActive(false);
                return;
            }

            if (!shadowLayer)
            {
                shadowLayer = UiFactory.Rect("Tenfold Shadow", fxBodyLayer, 0, 0, 1, 1);
                shadowWake = UiFactory.Panel("Shadow rush blue wake", shadowLayer, 0, 0, 1, 1, Color.white);
                shadowCore = UiFactory.Panel("Shadow rush sharp core", shadowLayer, 0, 0, 1, 1, Color.white);
                var rush = UiFactory.Rect("Thrust wind", shadowLayer, 0, 0, 520, 520);
                shadowRush = rush.gameObject.AddComponent<DualRushGraphic>();
                shadowRush.raycastTarget = false;
                for (int i = 0; i < shadowRays.Length; i++)
                {
                    shadowRays[i] = UiFactory.Panel("Thin rush ray", shadowLayer, 0, 0, 1, 1, Color.white);
                    shadowRays[i].raycastTarget = false;
                }
                shadowNinja = UiFactory.Panel("Ninja rush silhouette", shadowLayer, 0, 0, 1, 1, Color.white);
                shadowWake.raycastTarget = shadowCore.raycastTarget = shadowNinja.raycastTarget = false;
            }

            float progress = Mathf.Clamp01((battle.ShadowAge - pass.StartedAt) / ArenaBattle.ShadowPassDuration);
            shadowLayer.gameObject.SetActive(progress < 1);
            if (progress >= 1)
                return;
            var lift = new Vector2(0, 46);
            var from = ScreenPoint(pass.From) - lift;
            var at = ScreenPoint(pass.From + (pass.To - pass.From) * progress) - lift;
            float fade = Mathf.Sin(Mathf.PI * Mathf.Clamp(progress, .08f, .99f));
            Stroke(shadowWake, Vector2.Lerp(from, at, .24f), at, 23 * fade);
            Stroke(shadowCore, Vector2.Lerp(from, at, .05f), at, 5 * fade);
            shadowWake.color = new Color(.10f, .70f, 1, .48f * fade);
            shadowCore.color = new Color(.77f, .98f, 1, .87f * fade);
            Place(shadowRush.rectTransform, at);
            shadowRush.Direction = pass.Direction;
            shadowRush.Duration = ArenaBattle.ShadowPassDuration;
            shadowRush.Age = ArenaBattle.ShadowPassDuration * progress;
            shadowRush.Unit = Unit * 1.22f;
            shadowRush.SetVerticesDirty();
            var forward = (ScreenPoint(pass.To) - ScreenPoint(pass.From)).normalized;
            var lateral = new Vector2(-forward.y, forward.x);
            for (int i = 0; i < shadowRays.Length; i++)
            {
                float seed = Mathf.Repeat(i * .618f + pass.StartedAt * 4.78f, 1);
                var root = at + lateral * Mathf.Lerp(-32, 32, i / (float)(shadowRays.Length - 1));
                var end = root - forward * Mathf.Lerp(49, 220, seed);
                Stroke(shadowRays[i], root, end + lateral * (seed - .5f) * 43, Mathf.Lerp(.8f, 2.4f, seed));
                shadowRays[i].color = new Color(.67f, .96f, 1, fade * (.42f + seed * .33f));
            }
            NinjaSprites.Apply(shadowNinja, NinjaSprites.Dash, pass.Direction.X < 0);
            Place(shadowNinja.rectTransform, at + lift);
            shadowNinja.color = new Color(.64f, .90f, 1, .94f * fade);
        }

        // Tổng quan: Hiện bóng ninja và ba vạch tốc độ cho thẻ trong kho.
        void DrawShadowPreview(RectTransform parent, float width, float height)
        {
            for (int i = 0; i < 3; i++)
            {
                var line = UiFactory.Panel("Tenfold speed line", parent, 0, 0, 1, 1, new Color(.30f, .83f, 1, .65f));
                line.raycastTarget = false;
                Stroke(line, new Vector2(width * .09f, height * (.58f + i * .10f)),
                    new Vector2(width * .92f, height * (.29f + i * .10f)), Mathf.Max(1, height * .034f));
            }
            ShowSprite("Tenfold Shadow player", parent, NinjaSprites.Get(NinjaSprites.Dash),
                width * .18f, height * .06f, width * .65f, height * .88f);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ShadowResidueGraphic : MaskableGraphic
    {
        const float Lifetime = .39f;
        sealed class Trail
        {
            public Vector2 From, To;
            public float Seed, Age;
        }
        readonly List<Trail> trails = new List<Trail>(4);

        public void AddTrail(Vector2 from, Vector2 to, float seed) =>
            trails.Add(new Trail { From = from, To = to, Seed = seed });

        // Tổng quan: Giảm độ rõ của từng vệt theo tuổi, chồng được vài vệt một lúc.
        public void Advance(float dt)
        {
            if (trails.Count == 0)
                return;
            for (int i = trails.Count - 1; i >= 0; i--)
            {
                trails[i].Age += dt;
                if (trails[i].Age >= Lifetime)
                    trails.RemoveAt(i);
            }
            SetVerticesDirty();
        }

        // Tổng quan: Vẽ tia đứt khúc dài trên đường đã phi, với nhánh nhỏ và lõi sáng tan dần.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var trail in trails)
            {
                float fade = 1 - trail.Age / Lifetime;
                fade *= fade;
                var forward = (trail.To - trail.From).normalized;
                var side = new Vector2(-forward.y, forward.x);
                var previous = trail.From;
                const int steps = 15;
                for (int i = 1; i <= steps; i++)
                {
                    float u = i / (float)steps;
                    float zig = Mathf.Sin(i * 4.6f + trail.Seed * 7 + trail.Age * 27) * (11 + 6 * Mathf.Sin(i * 2.8f));
                    var next = Vector2.Lerp(trail.From, trail.To, u) + side * (zig * Mathf.Sin(u * Mathf.PI));
                    InkMesh.Line(vh, previous, next, new Color(.09f, .65f, 1, fade * .3f), 4.6f);
                    InkMesh.Line(vh, previous, next, new Color(.66f, .99f, 1, fade * .82f), 1.35f);
                    if (i % 3 == 0 && i < steps)
                        InkMesh.Line(vh, next, next - forward * 18 + side * (zig * 2.7f), new Color(.28f, .82f, 1, fade * .55f), .9f);
                    previous = next;
                }
            }
        }
    }
}
