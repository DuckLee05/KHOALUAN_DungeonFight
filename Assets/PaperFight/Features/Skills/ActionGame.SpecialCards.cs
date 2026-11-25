// ============================================================================
// CHỨC NĂNG: HIỂN THỊ BÃO SÉT, PHI TIÊU VÀ BOM
// ============================================================================
using System.Collections.Generic;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {
        // ---------------- DỮ LIỆU HIỂN THỊ ----------------
        sealed class SpecialCardView
        {
            public SpecialCardGraphic Body, Ground;
        }

        readonly Dictionary<int, SpecialCardView> specialViews = new Dictionary<int, SpecialCardView>();
        readonly HashSet<int> shownSpecialEffects = new HashSet<int>();
        readonly List<int> endedSpecialEffects = new List<int>();
        SpecialCardGraphic stormAura;
        Image stormClock, stormClockFill;

        // Tổng quan: Hiện vầng lửa quanh player và cập nhật các vật vừa được phóng.
        // Gọi ScreenPoint, Place trong ActionGame.WorldViewTools.cs.
        void RenderSpecialCardViews()
        {
            RenderStormAura();
            shownSpecialEffects.Clear();
            foreach (var effect in battle.SpecialEffects)
            {
                if (effect.Age < 0)
                    continue;
                shownSpecialEffects.Add(effect.Id);
                if (!specialViews.TryGetValue(effect.Id, out var graphics))
                {
                    var view = NewSpecialGraphic(fxBodyLayer, "Special card " + effect.Kind, 600);
                    graphics = new SpecialCardView { Body = view };
                    if (effect.Kind == SpecialCardEffectKind.Lightning)
                    {
                        // roomLayer nằm dưới tất cả lớp tường. Thân tia vẫn ở fxBodyLayer.
                        graphics.Ground = NewSpecialGraphic(roomLayer, "Lightning ground impact", 220);
                        graphics.Ground.Kind = effect.Kind;
                        graphics.Ground.Pattern = effect.Id;
                        graphics.Ground.LightningGroundOnly = true;
                        graphics.Ground.PreviewScale = effect.GroundScale;
                    }
                    view.Kind = effect.Kind;
                    view.Pattern = effect.Id;
                    view.AreaPixels = effect.Radius * Unit;
                    if (effect.Kind == SpecialCardEffectKind.RapidCut)
                    {
                        var start = ScreenPoint(effect.From) - ScreenPoint(effect.Point);
                        view.CutFrom = new Vector2(start.x, -start.y);
                    }
                    view.SetMaterialDirty();
                    specialViews.Add(effect.Id, graphics);
                }
                float progress = Mathf.Clamp01(effect.Age / effect.Duration);
                var point = effect.Point;
                float lift = 0;
                if (effect.Kind == SpecialCardEffectKind.Bomb)
                {
                    point = effect.From + (point - effect.From) * progress;
                    lift = Mathf.Sin(progress * Mathf.PI) * 73 + (1 - progress) * 44;
                }
                if (effect.Kind == SpecialCardEffectKind.Shuriken)
                    lift = 28;
                else if (effect.Kind == SpecialCardEffectKind.RapidCut)
                    lift = 50;
                var screen = ScreenPoint(point);
                UpdateSpecialGraphic(graphics.Body, screen - new Vector2(0, lift), effect.Age, progress);
                if (graphics.Ground)
                    UpdateSpecialGraphic(graphics.Ground, screen, effect.Age, progress);
            }

            endedSpecialEffects.Clear();
            foreach (var id in specialViews.Keys)
                if (!shownSpecialEffects.Contains(id))
                    endedSpecialEffects.Add(id);
            foreach (var id in endedSpecialEffects)
            {
                RemoveSpecialCardView(specialViews[id]);
                specialViews.Remove(id);
            }
        }

        // Tổng quan: Đặt hình tại cùng điểm chạm và dùng chung tuổi hiệu ứng cho mặt sàn và thân tia.
        static void UpdateSpecialGraphic(SpecialCardGraphic graphic, Vector2 screen, float age, float progress)
        {
            Place(graphic.rectTransform, screen);
            graphic.Age = age;
            graphic.Progress = progress;
            graphic.SetVerticesDirty();
        }

        // Tổng quan: Tắt rồi dọn cả thân lẫn mặt đất khi tia hết hoặc khi rời phòng.
        void RemoveSpecialCardView(SpecialCardView graphics)
        {
            RemoveGraphic(graphics.Body);
            RemoveGraphic(graphics.Ground);
            void RemoveGraphic(SpecialCardGraphic graphic)
            {
                if (!graphic)
                    return;
                graphic.gameObject.SetActive(false);
                Destroy(graphic.gameObject);
            }
        }

        // Tổng quan: Đặt lửa quanh thân và một thanh xanh đếm ngược trên đầu.
        void RenderStormAura()
        {
            bool visible = battle.StormTime > 0 && !battle.Lost && !battle.PlayerUltimateActive;
            if (visible && !stormAura)
            {
                stormAura = NewSpecialGraphic(fxGlowLayer, "Living storm aura", 280);
                stormAura.Aura = true;
                stormClock = UiFactory.Panel("Storm time remaining", fxBodyLayer, 0, 0, 65, 8, new Color(.025f, .09f, .12f, .93f));
                stormClock.raycastTarget = false;
                stormClockFill = UiFactory.Panel("Storm time fill", stormClock.transform, 2, 2, 61, 4, new Color(.31f, 1f, .85f));
                stormClockFill.raycastTarget = false;
            }
            if (!stormAura)
                return;
            stormAura.gameObject.SetActive(visible);
            stormClock.gameObject.SetActive(visible);
            if (!visible)
                return;
            var feet = ScreenPoint(battle.PlayerFootprint.Center);
            Place(stormAura.rectTransform, feet - new Vector2(0, 109 + ninjaHover));
            Place(stormClock.rectTransform, feet - new Vector2(32.5f, 165 + ninjaHover));
            stormClockFill.rectTransform.sizeDelta = new Vector2(61 * battle.StormTime / ArenaBattle.StormDuration, 4);
            stormAura.Age = ArenaBattle.StormDuration - battle.StormTime;
            stormAura.Progress = Mathf.Clamp01(battle.StormTime * 4);
            stormAura.SetVerticesDirty();
        }

        // Tổng quan: Tạo một lớp hình riêng, không bắt thao tác chuột.
        static SpecialCardGraphic NewSpecialGraphic(Transform parent, string name, float size)
        {
            var host = UiFactory.Rect(name, parent, 0, 0, size, size);
            host.pivot = new Vector2(.5f, .5f);
            var view = host.gameObject.AddComponent<SpecialCardGraphic>();
            view.raycastTarget = false;
            return view;
        }

        // Tổng quan: Hiện biểu tượng của lá trong kho, ô trang bị và trên mặt bài.
        void DrawSpecialCardPreview(RectTransform parent, string id, float width, float height)
        {
            var view = NewSpecialGraphic(parent, "Special card art", Mathf.Min(width, height));
            Place(view.rectTransform, new Vector2(width * .5f, height * (id == PlayerSkills.StormId ? .68f : .5f)));
            view.PreviewScale = Mathf.Min(width, height) / 172f;
            view.Aura = id == PlayerSkills.StormId;
            view.Kind = id == PlayerSkills.BombId ? SpecialCardEffectKind.Blast : SpecialCardEffectKind.Shuriken;
            view.Progress = view.Aura ? 1 : .39f;
            view.Age = .39f;
            view.SetMaterialDirty();
            view.SetVerticesDirty();
        }

        // Tổng quan: Dọn hình của trận cũ để góc nhìn phòng và Defeat không còn vệt thừa.
        void ClearSpecialCardViews()
        {
            foreach (var view in specialViews.Values)
                RemoveSpecialCardView(view);
            specialViews.Clear();
            if (stormAura) Destroy(stormAura.gameObject);
            if (stormClock) Destroy(stormClock.gameObject);
            stormAura = null;
            stormClock = stormClockFill = null;
        }
    }
}
