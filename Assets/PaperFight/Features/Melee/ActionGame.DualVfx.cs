// ============================================================================
// CHỨC NĂNG: HIỂN THỊ VỆT SONG ĐAO
// ============================================================================
using System.Collections.Generic;
using PaperFight.Realtime;
using UnityEngine;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {
        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        readonly Dictionary<int, BladeEnergyGraphic> bladeTrails = new Dictionary<int, BladeEnergyGraphic>();
        readonly Dictionary<int, DualRushGraphic> rushTrails = new Dictionary<int, DualRushGraphic>();
        readonly HashSet<int> liveBladeTrails = new HashSet<int>();
        readonly List<int> endedBladeTrails = new List<int>();

        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Hiện vệt xanh cho mỗi nhát đang chạy và dọn vệt đã kết thúc.
        // Luồng xử lý: Mỗi nhát dùng chung một hình qua các khung. Đòn phi thêm
        // đầu lao và vệt phía sau. Khi mã nhát biến mất, hình tương ứng được dọn.
        // Gọi Rect trong UiFactory.cs và ScreenPoint, Place trong ActionGame.WorldViewTools.cs.
        void RenderDualBladeEffects()
        {
            liveBladeTrails.Clear();
            foreach (var effect in battle.DualEffects)
            {
                liveBladeTrails.Add(effect.Id);
                if (!bladeTrails.TryGetValue(effect.Id, out var view))
                {
                    var host = UiFactory.Rect("Dual blade energy", fxBodyLayer, 0, 0, 400, 400);
                    view = host.gameObject.AddComponent<BladeEnergyGraphic>();
                    view.raycastTarget = false;
                    view.Unit = Unit;
                    bladeTrails.Add(effect.Id, view);
                }
                var position = ScreenPoint(effect.Origin);
                Place(view.rectTransform, position);
                if (view.Effect == null)
                {
                    view.Effect = effect;
                    view.SetMaterialDirty();
                }
                view.SetVerticesDirty();

                if (!DualRush.IsSkill(effect.Skill))
                    continue;
                // Nét phi mới đã có lõi và khí riêng; giữ lớp dưới khi dùng hiệu ứng cũ.
                view.enabled = !BladeEnergyGraphic.RefinedTexture(SkillShape.Thrust);
                if (!rushTrails.TryGetValue(effect.Id, out var rush))
                {
                    var host = UiFactory.Rect("Dual blade rush", fxBodyLayer, 0, 0, 400, 400);
                    rush = host.gameObject.AddComponent<DualRushGraphic>();
                    rush.raycastTarget = false;
                    rush.Unit = Unit;
                    rushTrails.Add(effect.Id, rush);
                }
                Place(rush.rectTransform, position);
                rush.Direction = effect.Hit.Direction;
                rush.Age = effect.Age;
                rush.Duration = effect.Skill.Stroke;
                rush.SetVerticesDirty();
            }

            endedBladeTrails.Clear();
            foreach (var id in bladeTrails.Keys)
                if (!liveBladeTrails.Contains(id))
                    endedBladeTrails.Add(id);
            foreach (int id in endedBladeTrails)
            {
                if (bladeTrails[id])
                    Destroy(bladeTrails[id].gameObject);
                bladeTrails.Remove(id);
                if (rushTrails.TryGetValue(id, out var rush) && rush)
                    Destroy(rush.gameObject);
                rushTrails.Remove(id);
            }
        }

        // Tổng quan: Dọn các vệt đánh còn hiện khi đổi phòng hoặc quay về menu.
        void ClearDualBladeEffects()
        {
            foreach (var trail in bladeTrails.Values)
                if (trail) Destroy(trail.gameObject);
            foreach (var trail in rushTrails.Values)
                if (trail) Destroy(trail.gameObject);
            bladeTrails.Clear();
            rushTrails.Clear();
        }
    }
}
