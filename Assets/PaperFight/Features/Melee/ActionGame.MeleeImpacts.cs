// ============================================================================
// CHỨC NĂNG: ĐÁNH SONG ĐAO VÀ CHẠM ĐÒN
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        readonly Dictionary<int, MeleeImpactGraphic> impactViews = new Dictionary<int, MeleeImpactGraphic>();

        readonly List<int> expiredImpacts = new List<int>();

        readonly Stack<MeleeImpactGraphic> impactPool = new Stack<MeleeImpactGraphic>();

        readonly Dictionary<MeleeImpactGraphic, MeleeGlowGraphic> impactLights = new Dictionary<MeleeImpactGraphic, MeleeGlowGraphic>();

        readonly HashSet<int> liveEffectIds = new HashSet<int>();

        readonly HashSet<PaperFight.Realtime.Foe> impactedFoes = new HashSet<PaperFight.Realtime.Foe>();


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Hiển thị các vệt và ánh sáng khi đòn cận chiến chạm quái.
        // Luồng xử lý: Game xác định những hiệu ứng còn hoạt động và cất hình đã hết để dùng lại. Với mỗi hiệu ứng còn lại, game tạo hoặc lấy lại vệt cùng ánh sáng, đặt theo vị trí và góc chạm; khi quái còn sống, hình tiếp tục theo quái.
        // Gọi Place, ScreenPoint trong ActionGame.WorldViewTools.cs.
        // Gọi Rect trong UiFactory.cs.
        void RenderMeleeImpacts()
        {
            liveEffectIds.Clear();
            impactedFoes.Clear();
            foreach (var e in battle.MeleeImpacts)
            {
                liveEffectIds.Add(e.Id);
                impactedFoes.Add(e.Target);
            }

            expiredImpacts.Clear();
            foreach (var pair in impactViews)
                if (!liveEffectIds.Contains(pair.Key))
                    expiredImpacts.Add(pair.Key);
            foreach (int id in expiredImpacts)
            {
                var old = impactViews[id];
                old.Impact = null;
                impactLights[old].Impact = null;
                impactLights[old].gameObject.SetActive(false);
                old.gameObject.SetActive(false);
                impactPool.Push(old);
                impactViews.Remove(id);
            }

            foreach (var effect in battle.MeleeImpacts)
            {
                if (!impactViews.TryGetValue(effect.Id, out var view) || !view)
                {
                    if (impactPool.Count > 0)
                    {
                        view = impactPool.Pop();
                        view.gameObject.SetActive(true);
                        impactLights[view].gameObject.SetActive(true);
                        view.transform.SetAsLastSibling();
                    }
                    else
                    {
                        var rect = UiFactory.Rect("White red melee contact " + effect.SkillId, contactBodyLayer, 0, 0, 120, 70);
                        view = rect.gameObject.AddComponent<MeleeImpactGraphic>();
                        view.raycastTarget = false;
                        impactViews[effect.Id] = view;
                        var haloRect = UiFactory.Rect("Red contact glow", contactGlowLayer, 0, 0, 120, 70);
                        var light = haloRect.gameObject.AddComponent<MeleeGlowGraphic>();
                        light.Unit = Unit;
                        light.material = MeleeGlowGraphic.GlowMaterial;
                        light.raycastTarget = false;
                        impactLights[view] = light;
                    }

                    impactViews[effect.Id] = view;
                }

                var position = effect.Target.Hp > 0 ? effect.Target.HurtCenter + effect.Offset : effect.Position;
                view.Impact = effect;
                view.Unit = Unit;
                Place(view.rectTransform, ScreenPoint(position));
                view.rectTransform.localRotation = Quaternion.Euler(0, 0, -effect.Angle);
                view.SetVerticesDirty();
                var glow = impactLights[view];
                glow.Impact = effect;
                Place(glow.rectTransform, ScreenPoint(position));
                glow.rectTransform.localRotation = view.rectTransform.localRotation;
                glow.SetVerticesDirty();
            }
        }

        // Tổng quan: Dọn các hình và ánh sáng đánh trúng quái.
        // Luồng xử lý: Game xóa từng vệt cùng ánh sáng tương ứng, rồi làm trống thông tin hiệu ứng đang hiện, hình đã cất và quái đang có vệt trúng.
        void ClearMeleeImpacts()
        {
            foreach (var pair in impactLights)
            {
                if (pair.Key)
                    Destroy(pair.Key.gameObject);
                if (pair.Value)
                    Destroy(pair.Value.gameObject);
            }

            impactViews.Clear();
            impactLights.Clear();
            impactPool.Clear();
            impactedFoes.Clear();
        }
    }
}
